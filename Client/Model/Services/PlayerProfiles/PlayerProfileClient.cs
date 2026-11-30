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
            bool requestStarted = false;
            try
            {
                EndpointAddress endpointAddress = new EndpointAddress(
                    ServerEndpointConfig.BuildServiceUri(ServerEndpointConfig.PlayerProfileServicePath));
                channelFactory = new ChannelFactory<IPlayerProfileService>(
                    EndpointConfigurationName, endpointAddress);
                IPlayerProfileService service = channelFactory.CreateChannel();
                channel = (IClientChannel)service;
                requestStarted = true;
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
                operationResult = CreateConnectionFailure(ex, isWriteOperation, requestStarted);
            }
            catch (TimeoutException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, requestStarted);
            }
            catch (ConfigurationErrorsException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, requestStarted);
            }
            catch (UriFormatException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, requestStarted);
            }
            catch (ArgumentException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, requestStarted);
            }
            catch (InvalidOperationException ex)
            {
                operationResult = CreateConnectionFailure(ex, isWriteOperation, requestStarted);
            }
            finally
            {
                GameChannelCloser.CloseChannel(channel, _logger);
                GameChannelCloser.CloseChannel(channelFactory, _logger);
            }
            return operationResult;
        }

        private PlayerProfileClientResult CreateConnectionFailure(Exception failure, bool isWriteOperation,
            bool requestStarted)
        {
            _logger.Warning(ConnectionFailureTemplate, failure.GetType().Name);
            string feedbackKey = "Profile_ConnectionFailed";
            bool isConfigurationFailure = failure is ConfigurationErrorsException || failure is ArgumentException ||
                failure is UriFormatException || (!requestStarted && failure is InvalidOperationException);
            if (failure is TimeoutException)
            {
                feedbackKey = "Profile_ConnectionTimeout";
            }
            else if (isConfigurationFailure)
            {
                feedbackKey = "Profile_ClientConfigurationInvalid";
            }
            return new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                FeedbackResourceKey = feedbackKey,
                IsSaveUnconfirmed = isWriteOperation && requestStarted && !isConfigurationFailure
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
