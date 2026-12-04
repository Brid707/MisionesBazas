using System;
using System.Configuration;
using System.ServiceModel;
using System.Threading.Tasks;

using Model.PlayerProfileService;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>Uses bounded protected WCF calls and reports uncertain writes without automatic resubmission.</summary>
    public sealed class PlayerProfileClient : IPlayerProfileClient
    {
        private const string EndpointConfigurationName = "PlayerProfileEndpoint";
        private const string ConnectionFailureTemplate = "Profile connection failed with {ExceptionType}.";
        private readonly ILoggerService _logger;

        public PlayerProfileClient(ILoggerService logger)
        {
            _logger = logger;
        }

        public Task<PlayerProfileClientResult> GetPublicProfileAsync(PublicPlayerProfileLookup profileLookup)
        {
            return Task.Run(() => Execute(service => service.GetPublicProfile(profileLookup), CreatePublicReadResult,
                false));
        }

        private static PlayerProfileClientResult CreatePublicReadResult(PublicPlayerProfileDetails profile)
        {
            return profile == null
                ? new PlayerProfileClientResult { FailureReason = PlayerProfileFailureReason.ProfileNotFound }
                : new PlayerProfileClientResult { PublicProfile = profile };
        }

        public Task<PlayerProfileClientResult> GetOwnProfileAsync(string accountSessionToken)
        {
            return Task.Run(() => Execute(service => service.GetOwnProfile(accountSessionToken), CreateReadResult,
                false));
        }

        public Task<PlayerProfileClientResult> UpdateOwnBiographyAsync(ProfileBiographyUpdate biographyUpdate)
        {
            return Task.Run(() => Execute(service => service.UpdateOwnBiography(biographyUpdate), CreateWriteResult,
                true));
        }

        public Task<PlayerProfileClientResult> GetExperienceLeaderboardAsync(int maxEntries)
        {
            return Task.Run(() => Execute(service => service.GetExperienceLeaderboard(maxEntries),
                CreateLeaderboardResult, false));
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
                EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                    ServerEndpointConfig.PlayerProfileServicePath);
                channelFactory = new ChannelFactory<IPlayerProfileService>(
                    EndpointConfigurationName, endpointAddress);
                IPlayerProfileService service = channelFactory.CreateChannel();
                channel = (IClientChannel)service;
                hasRequestStarted = true;
                operationResult = createResult(operation(service));
            }
            catch (FaultException<PlayerProfileFault> ex)
            {
                operationResult = new PlayerProfileClientResult
                {
                    FailureReason = ex.Detail.FailureReason,
                    IsSaveUnconfirmed = isWriteOperation &&
                        ex.Detail.FailureReason == PlayerProfileFailureReason.ProfileUnavailable
                };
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

        private static PlayerProfileClientResult CreateReadResult(PlayerProfileDetails profile)
        {
            return new PlayerProfileClientResult { Profile = profile };
        }

        private static PlayerProfileClientResult CreateWriteResult(string biography)
        {
            return new PlayerProfileClientResult { SavedBiography = biography };
        }

        private static PlayerProfileClientResult CreateLeaderboardResult(PlayerLeaderboardEntry[] entries)
        {
            return new PlayerProfileClientResult { LeaderboardEntries = entries };
        }
    }
}
