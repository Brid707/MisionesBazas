using System;
using System.Configuration;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Threading.Tasks;
using TrickTakingMissions.Logging.Abstractions.Ports;
using UserContract = Model.GameServices.User;

namespace Model.Services
{
    /// <summary>Uses one short-lived protected channel for each guest identity request.</summary>
    public sealed class GuestSessionClient : IGuestSessionClient
    {
        private const string ConnectionFailureTemplate = "Guest session request failed with {ExceptionType}.";
        private const string RequestRejectedTemplate =
            "The server rejected the guest session request with {ExceptionType}.";

        private readonly ILoggerService _logger;
        private readonly Func<IGuestSessionChannel> _createChannel;

        public GuestSessionClient(ILoggerService logger)
            : this(logger, () => new GuestSessionChannel())
        {
        }

        internal GuestSessionClient(ILoggerService logger, Func<IGuestSessionChannel> createChannel)
        {
            _logger = logger;
            _createChannel = createChannel;
        }

        public Task<User> StartGuestSessionAsync()
        {
            return Task.Run<User>(RequestGuestSessionAsync);
        }

        private async Task<User> RequestGuestSessionAsync()
        {
            IGuestSessionChannel channel = null;
            User guest = null;
            try
            {
                channel = _createChannel();
                UserContract issuedGuest = await channel.StartGuestSessionAsync();
                guest = UserContractMapper.MapUser(issuedGuest);
            }
            catch (FaultException ex)
            {
                _logger.Warning(RequestRejectedTemplate, ex.GetType().Name);
            }
            catch (CommunicationException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (TimeoutException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (UriFormatException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (ArgumentException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (SecurityException ex)
            {
                LogConnectionFailure(ex);
            }
            catch (CryptographicException ex)
            {
                LogConnectionFailure(ex);
            }
            finally
            {
                GameChannelCloser.CloseChannel(channel, _logger);
            }

            return guest;
        }

        private void LogConnectionFailure(Exception failure)
        {
            _logger.Warning(ConnectionFailureTemplate, failure.GetType().Name);
        }
    }
}
