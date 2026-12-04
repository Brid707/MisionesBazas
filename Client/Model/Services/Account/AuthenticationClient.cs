using System;
using System.Configuration;
using System.ServiceModel;

using Model.GameServices;
using Model.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>
    /// Manages client-side WCF communication and handles duplex authentication callbacks.
    /// </summary>
    public sealed class AuthenticationClient : IAuthenticationClient, IUserLoginCallback
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IUserLogin";
        private const string StageConfiguration = "Configuration";
        private const string StageChannelOpening = "ChannelOpening";
        private const string StageSubmitted = "Submitted";
        private const string LoginOperationName = "Login";
        private const string CategoryConnection = "Connection";
        private const string CategoryTimeout = "Timeout";
        private const string CategoryCommunicationOrSecurity = "CommunicationOrSecurity";
        private const string CategoryConfiguration = "Configuration";
        private const string CategoryConfigurationOrChannelState = "ConfigurationOrChannelState";
        private const string LoginFailureTemplate =
            "Login request failed: {FailureCategory}, {Operation}, {Stage}.";
        private const string DisposeCloseFaultTemplate =
            "Communication fault ({ExceptionType}) while closing authentication channel during dispose; aborting.";
        private const string DisposeTimeoutTemplate =
            "Timed out ({ExceptionType}) while closing authentication channel during dispose; aborting.";

        private readonly ILoggerService _logger;
        private UserLoginClient _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthenticationClient"/> class.
        /// </summary>
        /// <param name="logger">The logger used to record WCF communication faults.</param>
        public AuthenticationClient(ILoggerService logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Occurs when an authentication request completes on the server.
        /// </summary>
        public event EventHandler<LoginCompletedEventArgs> LoginCompleted;

        /// <summary>
        /// Occurs when a network or communication fault prevents completing the request.
        /// </summary>
        public event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        /// <summary>
        /// Hashes the supplied password and submits an asynchronous login request to the server.
        /// </summary>
        /// <param name="email">The normalized email address of the account to authenticate.</param>
        /// <param name="plainPassword">The plain-text password provided by the user.</param>
        /// <returns>True if the request was dispatched to the server; otherwise, false.</returns>
        public bool SubmitLogin(string email, string plainPassword)
        {
            string passwordHash = PasswordHasher.ComputeSha256Hash(plainPassword);
            return IsLoginRequestSent(email, passwordHash);
        }

        /// <summary>
        /// Sends an asynchronous user login request to the authentication service.
        /// </summary>
        /// <param name="emailOrUsername">The email or username of the account to authenticate.</param>
        /// <param name="passwordHash">The SHA-256 hash of the password.</param>
        /// <returns>True if the request was successfully dispatched to the server; otherwise, false.</returns>
        public bool IsLoginRequestSent(string emailOrUsername, string passwordHash)
        {
            bool isRequestSent = false;
            string stage = StageConfiguration;

            try
            {
                _client?.Abort();
                InitializeClient();
                stage = StageChannelOpening;
                _client.Open();
                stage = StageSubmitted;
                _client.Login(emailOrUsername, passwordHash);
                isRequestSent = true;
            }
            catch (EndpointNotFoundException)
            {
                HandleSubmissionFailure(AuthenticationErrorType.ConnectionFailed, CategoryConnection, stage);
            }
            catch (TimeoutException)
            {
                HandleSubmissionFailure(AuthenticationErrorType.Timeout, CategoryTimeout, stage);
            }
            catch (CommunicationException)
            {
                HandleSubmissionFailure(AuthenticationErrorType.CommunicationError,
                    CategoryCommunicationOrSecurity, stage);
            }
            catch (ConfigurationErrorsException)
            {
                HandleSubmissionFailure(AuthenticationErrorType.ClientConfigurationInvalid,
                    CategoryConfiguration, stage);
            }
            catch (ArgumentException)
            {
                HandleSubmissionFailure(AuthenticationErrorType.ClientConfigurationInvalid,
                    CategoryConfiguration, stage);
            }
            catch (InvalidOperationException)
            {
                AuthenticationErrorType errorType = stage == StageConfiguration
                    ? AuthenticationErrorType.ClientConfigurationInvalid
                    : AuthenticationErrorType.ConnectionFailed;
                HandleSubmissionFailure(errorType, CategoryConfigurationOrChannelState, stage);
            }

            return isRequestSent;
        }

        /// <summary>
        /// Callback method invoked by the server with the result of a login operation.
        /// </summary>
        /// <param name="isSuccessful">Indicates whether the authentication attempt succeeded.</param>
        /// <param name="message">A descriptive response message regarding the login result.</param>
        /// <param name="user">The authenticated user profile data, or null if login failed.</param>
        public void LoginResult(bool isSuccessful, string message, User user)
        {
            LoginCompleted?.Invoke(this, new LoginCompletedEventArgs(isSuccessful, message, user));
        }

        /// <summary>
        /// Releases all managed resources used by the <see cref="AuthenticationClient"/>.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void InitializeClient()
        {
            InstanceContext instanceContext = new InstanceContext(this);
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.UserLoginServicePath);
            _client = new UserLoginClient(instanceContext, EndpointConfigurationName, endpointAddress);
        }

        private void HandleSubmissionFailure(AuthenticationErrorType errorType, string category, string stage)
        {
            _client?.Abort();
            _logger.Warning(LoginFailureTemplate, category, LoginOperationName, stage);
            ConnectionErrorOccurred?.Invoke(this, new ConnectionErrorEventArgs(errorType));
        }

        private void Dispose(bool shouldDispose)
        {
            if (shouldDispose && _client != null)
            {
                try
                {
                    if (_client.State != CommunicationState.Closed && _client.State != CommunicationState.Faulted)
                    {
                        _client.Close();
                    }
                    else
                    {
                        _client.Abort();
                    }
                }
                catch (CommunicationException ex)
                {
                    _logger.Warning(DisposeCloseFaultTemplate, ex.GetType().Name);
                    _client.Abort();
                }
                catch (TimeoutException ex)
                {
                    _logger.Warning(DisposeTimeoutTemplate, ex.GetType().Name);
                    _client.Abort();
                }
                finally
                {
                    _client = null;
                }
            }
        }
    }
}
