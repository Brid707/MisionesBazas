using System;
using System.Configuration;
using System.ServiceModel;
using System.Threading.Tasks;

using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>
    /// Manages client-side WCF communication for user account registration operations.
    /// Strictly complies with rules 16.3.1 (no using on WCF clients) and 16.3.2 (GameChannelCloser).
    /// </summary>
    public sealed class AccountManagementClient : IAccountManagementClient
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IAccountManagementService";
        private const string ConfigurationFailedLogTemplate =
            "Configured account management endpoint failed to load ({ExceptionType}); " +
            "refusing to fall back to an unprotected channel.";
        private const string RegisterUserOperationName = "RegisterUserAsync";

        private readonly ILoggerService _logger;
        private readonly WcfFaultHandler _faultHandler;
        private ChannelFactory<IAccountManagementServiceChannel> _channelFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="AccountManagementClient"/> class.
        /// </summary>
        /// <param name="logger">The logger used to record WCF communication faults.</param>
        public AccountManagementClient(ILoggerService logger)
        {
            _logger = logger;
            _faultHandler = new WcfFaultHandler(_logger, RaiseConnectionError);
            InitializeChannelFactory();
        }

        /// <inheritdoc />
        public event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        /// <inheritdoc />
        public async Task<AccountRegistrationResult> RegisterUserAsync(string username, string email,
            string passwordHash)
        {
            AccountRegistrationResult registrationResult = null;
            IAccountManagementServiceChannel channel = null;

            UserRegisterContract payload = new UserRegisterContract
            {
                Username = username,
                Email = email,
                PasswordHash = passwordHash
            };

            try
            {
                EnsureFactoryIsOpen();
                if (_channelFactory == null)
                {
                    RaiseConnectionError(AuthenticationErrorType.ConnectionFailed);
                }
                else
                {
                    channel = _channelFactory.CreateChannel();

                    OperationResultContract response = await channel.RegisterUserAsync(payload);

                    if (response != null)
                    {
                        registrationResult = new AccountRegistrationResult
                        {
                            IsSuccess = response.IsSuccess,
                            ErrorCode = response.ErrorCode,
                            Message = response.Message
                        };
                    }

                    GameChannelCloser.CloseChannel(channel, _logger);
                }
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, RegisterUserOperationName, channel);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, RegisterUserOperationName, channel);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, RegisterUserOperationName, channel);
            }

            return registrationResult;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void InitializeChannelFactory()
        {
            try
            {
                EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                    ServerEndpointConfig.AccountManagementServicePath);
                _channelFactory = new ChannelFactory<IAccountManagementServiceChannel>(
                    EndpointConfigurationName, endpointAddress);
            }
            catch (ConfigurationErrorsException ex)
            {
                HandleConfigurationFailure(ex.GetType().Name);
            }
            catch (InvalidOperationException ex)
            {
                HandleConfigurationFailure(ex.GetType().Name);
            }
            catch (CommunicationException ex)
            {
                HandleConfigurationFailure(ex.GetType().Name);
            }
        }

        private void HandleConfigurationFailure(string exceptionTypeName)
        {
            _logger.Warning(ConfigurationFailedLogTemplate, exceptionTypeName);
            _channelFactory = null;
        }

        private void EnsureFactoryIsOpen()
        {
            if (_channelFactory == null ||
                _channelFactory.State == CommunicationState.Faulted ||
                _channelFactory.State == CommunicationState.Closed)
            {
                InitializeChannelFactory();
            }
        }

        private void Dispose(bool shouldDispose)
        {
            if (shouldDispose && _channelFactory != null)
            {
                GameChannelCloser.CloseChannel(_channelFactory, _logger);
                _channelFactory = null;
            }
        }

        private void RaiseConnectionError(AuthenticationErrorType errorType)
        {
            ConnectionErrorOccurred?.Invoke(this, new ConnectionErrorEventArgs(errorType));
        }
    }
}
