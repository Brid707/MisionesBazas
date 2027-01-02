using System;
using System.Configuration;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.PlayerProfileService;
using TrickTakingMissions.Logging.Abstractions.Ports;
using CardSkinChangeContract = Model.PlayerProfileService.CardSkinChange;
using EquippedCardSkinContract = Model.PlayerProfileService.EquippedCardSkin;
using PlayerLeaderboardEntryContract = Model.PlayerProfileService.PlayerLeaderboardEntry;
using PlayerProfileDetailsContract = Model.PlayerProfileService.PlayerProfileDetails;
using ProfileBiographyUpdateContract = Model.PlayerProfileService.ProfileBiographyUpdate;
using PublicPlayerProfileDetailsContract = Model.PlayerProfileService.PublicPlayerProfileDetails;
using PublicPlayerProfileLookupContract = Model.PlayerProfileService.PublicPlayerProfileLookup;

namespace Model.Services
{
    /// <summary>Uses bounded protected WCF calls and reports uncertain writes without automatic resubmission.</summary>
    public sealed class PlayerProfileClient : IPlayerProfileClient
    {
        private const string ConnectionFailureTemplate = "Profile connection failed with {ExceptionType}.";
        private readonly ILoggerService _logger;
        private readonly IPlayerProfileChannelFactory _profileChannelFactory;

        public PlayerProfileClient(ILoggerService logger, IPlayerProfileChannelFactory profileChannelFactory)
        {
            _logger = logger;
            _profileChannelFactory = profileChannelFactory;
        }

        public Task<PlayerProfileClientResult> GetPublicProfileAsync(PublicPlayerProfileLookup profileLookup)
        {
            PublicPlayerProfileLookupContract lookupContract = PlayerProfileContractMapper.MapToContract(profileLookup);
            return Task.Run(() => Execute(service => service.GetPublicProfile(lookupContract), CreatePublicReadResult,
                false));
        }

        private static PlayerProfileClientResult CreatePublicReadResult(PublicPlayerProfileDetailsContract profile)
        {
            return profile == null
                ? new PlayerProfileClientResult { FailureReason = PlayerProfileFailureReason.ProfileNotFound }
                : new PlayerProfileClientResult
                {
                    PublicProfile = PlayerProfileContractMapper.MapPublicProfile(profile)
                };
        }

        public Task<PlayerProfileClientResult> GetOwnProfileAsync(string accountSessionToken)
        {
            return Task.Run(() => Execute(service => service.GetOwnProfile(accountSessionToken), CreateReadResult,
                false));
        }

        public Task<PlayerProfileClientResult> UpdateOwnBiographyAsync(ProfileBiographyUpdate biographyUpdate)
        {
            if (biographyUpdate == null)
            {
                return Task.FromResult(new PlayerProfileClientResult
                {
                    FailureReason = PlayerProfileFailureReason.InvalidBiography
                });
            }
            ProfileBiographyUpdateContract updateContract = PlayerProfileContractMapper.MapToContract(biographyUpdate);
            return Task.Run(() => Execute(service => service.UpdateOwnBiography(updateContract), CreateWriteResult,
                true));
        }

        public Task<PlayerProfileClientResult> GetExperienceLeaderboardAsync(int maxEntries)
        {
            return Task.Run(() => Execute(service => service.GetExperienceLeaderboard(maxEntries),
                CreateLeaderboardResult, false));
        }

        public Task<PlayerProfileClientResult> ChangeOwnCardSkinAsync(CardSkinChange cardSkinChange)
        {
            CardSkinChangeContract changeContract = PlayerProfileContractMapper.MapToContract(cardSkinChange);
            return Task.Run(() => Execute(service => service.ChangeOwnCardSkin(changeContract),
                CreateCardSkinChangeResult, true));
        }

        public Task<PlayerProfileClientResult> GetEquippedCardSkinsAsync(int[] participantUserIds)
        {
            return Task.Run(() => Execute(service => service.GetEquippedCardSkins(participantUserIds),
                CreateEquippedCardSkinsResult, false));
        }

        private PlayerProfileClientResult Execute<T>(Func<IPlayerProfileService, T> operation,
            Func<T, PlayerProfileClientResult> createResult, bool isWriteOperation)
        {
            ChannelFactory<IPlayerProfileService> channelFactory = null;
            IClientChannel channel = null;
            PlayerProfileClientResult operationResult;
            bool hasRequestStarted = false;
            try
            {
                channelFactory = _profileChannelFactory.CreateChannelFactory();
                channelFactory.Open();
                IPlayerProfileService service = channelFactory.CreateChannel();
                channel = (IClientChannel)service;
                channel.Open();
                hasRequestStarted = true;
                operationResult = createResult(operation(service));
            }
            catch (FaultException<PlayerProfileFault> ex)
            {
                PlayerProfileFailureReason failureReason = PlayerProfileContractMapper.MapFailureReason(
                    ex.Detail == null ? Model.PlayerProfileService.PlayerProfileFailureReason.ProfileUnavailable :
                        ex.Detail.FailureReason);
                operationResult = new PlayerProfileClientResult
                {
                    FailureReason = failureReason,
                    IsSaveUnconfirmed = isWriteOperation &&
                        failureReason == PlayerProfileFailureReason.ProfileUnavailable
                };
            }
            catch (SerializationException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            catch (CommunicationException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            catch (TimeoutException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            catch (ConfigurationErrorsException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            catch (UriFormatException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            catch (ArgumentException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            catch (InvalidOperationException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, hasRequestStarted);
            }
            finally
            {
                GameChannelCloser.CloseChannel(channel, _logger);
                GameChannelCloser.CloseChannel(channelFactory, _logger);
            }
            return operationResult;
        }

        private PlayerProfileClientResult CreateConnectionFailure(Exception failure, bool isWriteOperation,
            bool hasRequestStarted)
        {
            _logger.Warning(ConnectionFailureTemplate, failure.GetType().Name);
            PlayerProfileTransportErrorKind transportErrorKind = PlayerProfileTransportErrorKind.ConnectionFailed;
            bool isConfigurationFailure = failure is ConfigurationErrorsException || failure is ArgumentException ||
                failure is UriFormatException || (!hasRequestStarted && failure is InvalidOperationException);
            if (failure is TimeoutException)
            {
                transportErrorKind = PlayerProfileTransportErrorKind.ConnectionTimeout;
            }
            else if (isConfigurationFailure)
            {
                transportErrorKind = PlayerProfileTransportErrorKind.ClientConfigurationInvalid;
            }
            return new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                TransportErrorKind = transportErrorKind,
                IsSaveUnconfirmed = isWriteOperation && hasRequestStarted && !isConfigurationFailure
            };
        }

        private static PlayerProfileClientResult CreateReadResult(PlayerProfileDetailsContract profile)
        {
            return OwnProfileResultPolicy.NormalizeRead(new PlayerProfileClientResult
            {
                Profile = PlayerProfileContractMapper.MapOwnProfile(profile)
            });
        }

        private static PlayerProfileClientResult CreateWriteResult(string biography)
        {
            return OwnProfileResultPolicy.NormalizeSave(new PlayerProfileClientResult
            {
                SavedBiography = biography
            });
        }

        private static PlayerProfileClientResult CreateCardSkinChangeResult(byte savedCardSkinId)
        {
            return new PlayerProfileClientResult { SavedCardSkinId = savedCardSkinId };
        }

        private static PlayerProfileClientResult CreateEquippedCardSkinsResult(
            EquippedCardSkinContract[] equippedCardSkins)
        {
            return new PlayerProfileClientResult
            {
                EquippedCardSkins = PlayerProfileContractMapper.MapEquippedCardSkins(equippedCardSkins)
            };
        }

        private static PlayerProfileClientResult CreateLeaderboardResult(PlayerLeaderboardEntryContract[] entries)
        {
            return new PlayerProfileClientResult
            {
                LeaderboardEntries = PlayerProfileContractMapper.MapLeaderboard(entries)
            };
        }
    }
}
