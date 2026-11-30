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
        private const string FallbackEndpointLogTemplate =
            "Configured account management endpoint failed to load ({ExceptionType}); " +
            "falling back to default NetTcp endpoint.";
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
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
                EndpointAddress endpointAddress = new EndpointAddress(
                    ServerEndpointConfig.BuildServiceUri(ServerEndpointConfig.AccountManagementServicePath));
                _channelFactory = new ChannelFactory<IAccountManagementServiceChannel>(
                    EndpointConfigurationName, endpointAddress);
            }
            catch (ConfigurationErrorsException ex)
            {
                InitializeDefaultChannelFactory(ex.GetType().Name);
            }
            catch (InvalidOperationException ex)
            {
                InitializeDefaultChannelFactory(ex.GetType().Name);
            }
            catch (CommunicationException ex)
            {
                InitializeDefaultChannelFactory(ex.GetType().Name);
            }
        }

        private void InitializeDefaultChannelFactory(string exceptionTypeName)
        {
            _logger.Warning(FallbackEndpointLogTemplate, exceptionTypeName);
            NetTcpBinding binding = new NetTcpBinding(SecurityMode.None);
            EndpointAddress endpointAddress = new EndpointAddress(
                ServerEndpointConfig.BuildServiceUri(ServerEndpointConfig.AccountManagementServicePath));
            _channelFactory = new ChannelFactory<IAccountManagementServiceChannel>(binding, endpointAddress);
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

        private void Dispose(bool disposing)
        {
            if (disposing && _channelFactory != null)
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
