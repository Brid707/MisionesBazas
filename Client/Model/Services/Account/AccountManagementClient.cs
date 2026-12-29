using System;
using System.Collections.Generic;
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
    public sealed class AccountManagementClient : IAccountManagementClient, IAccountDeletionClient
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IAccountManagementService";
        private const string ConfigurationFailedLogTemplate =
            "Configured account management endpoint failed to load ({ExceptionType}); " +
            "refusing to fall back to an unprotected channel.";
        private const string RegisterUserOperationName = "RegisterUserAsync";

        private static readonly IReadOnlyDictionary<AccountOperationFailureReasonContract,
            AccountOperationFailureReason> RegistrationReasonsByContract =
            new Dictionary<AccountOperationFailureReasonContract, AccountOperationFailureReason>
            {
                { AccountOperationFailureReasonContract.None, AccountOperationFailureReason.None },
                {
                    AccountOperationFailureReasonContract.ValidationFailed,
                    AccountOperationFailureReason.ValidationFailed
                },
                {
                    AccountOperationFailureReasonContract.EmailAlreadyRegistered,
                    AccountOperationFailureReason.EmailAlreadyRegistered
                },
                {
                    AccountOperationFailureReasonContract.UsernameAlreadyRegistered,
                    AccountOperationFailureReason.UsernameAlreadyRegistered
                },
                {
                    AccountOperationFailureReasonContract.EmailPermanentlyBlocked,
                    AccountOperationFailureReason.EmailPermanentlyBlocked
                },
                {
                    AccountOperationFailureReasonContract.PersistenceFailure,
                    AccountOperationFailureReason.PersistenceFailure
                },
                {
                    AccountOperationFailureReasonContract.AccountCredentialClientRequired,
                    AccountOperationFailureReason.AccountCredentialClientRequired
                }
            };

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
                            FailureReason = MapRegistrationFailureReason(response.FailureReason)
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

        public async Task<AccountDeletionStatus> DeleteOwnAccountAsync(string accountSessionToken,
            string currentPassword)
        {
            AccountDeletionStatus status = AccountDeletionStatus.Unavailable;
            IAccountManagementServiceChannel channel = null;
            bool isDispatched = false;
            try
            {
                EnsureFactoryIsOpen();
                if (_channelFactory != null)
                {
                    channel = _channelFactory.CreateChannel();
                    var request = new AccountDeletionRequestContract
                    {
                        AccountSessionToken = accountSessionToken,
                        CurrentPasswordHash = Security.PasswordHasher.ComputeSha256Hash(currentPassword)
                    };
                    isDispatched = true;
                    status = MapDeletionStatus(await channel.DeleteOwnAccountAsync(request));
                    GameChannelCloser.CloseChannel(channel, _logger);
                }
            }
            catch (TimeoutException ex)
            {
                status = HandleDeletionFault(ex, isDispatched, channel);
            }
            catch (CommunicationException ex)
            {
                status = HandleDeletionFault(ex, isDispatched, channel);
            }
            catch (InvalidOperationException ex)
            {
                status = HandleDeletionFault(ex, isDispatched, channel);
            }

            return status;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private AccountDeletionStatus HandleDeletionFault(Exception failure, bool isDispatched,
            IAccountManagementServiceChannel channel)
        {
            if (failure is TimeoutException timeout)
            {
                _faultHandler.ReportFaultAndClose(timeout, nameof(DeleteOwnAccountAsync), channel);
            }
            else if (failure is CommunicationException communication)
            {
                _faultHandler.ReportFaultAndClose(communication, nameof(DeleteOwnAccountAsync), channel);
            }
            else
            {
                _logger.Warning(ConfigurationFailedLogTemplate, failure.GetType().Name);
                GameChannelCloser.CloseChannel(channel, _logger);
            }
            return isDispatched ? AccountDeletionStatus.ResultUnconfirmed : AccountDeletionStatus.Unavailable;
        }

        private static AccountDeletionStatus MapDeletionStatus(AccountDeletionStatusContract status)
        {
            AccountDeletionStatus mappedStatus;
            switch (status)
            {
                case AccountDeletionStatusContract.Deleted:
                    mappedStatus = AccountDeletionStatus.Deleted;
                    break;
                case AccountDeletionStatusContract.AuthenticationRequired:
                    mappedStatus = AccountDeletionStatus.AuthenticationRequired;
                    break;
                case AccountDeletionStatusContract.InvalidPassword:
                    mappedStatus = AccountDeletionStatus.InvalidPassword;
                    break;
                case AccountDeletionStatusContract.ActiveParticipation:
                    mappedStatus = AccountDeletionStatus.ActiveParticipation;
                    break;
                case AccountDeletionStatusContract.InvalidRequest:
                    mappedStatus = AccountDeletionStatus.InvalidRequest;
                    break;
                case AccountDeletionStatusContract.ResultUnconfirmed:
                    mappedStatus = AccountDeletionStatus.ResultUnconfirmed;
                    break;
                default:
                    mappedStatus = AccountDeletionStatus.Unavailable;
                    break;
            }

            return mappedStatus;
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

        private static AccountOperationFailureReason MapRegistrationFailureReason(
            AccountOperationFailureReasonContract contractReason)
        {
            return RegistrationReasonsByContract.TryGetValue(contractReason, out AccountOperationFailureReason reason)
                ? reason
                : AccountOperationFailureReason.PersistenceFailure;
        }

        private void RaiseConnectionError(AuthenticationErrorType errorType)
        {
            ConnectionErrorOccurred?.Invoke(this, new ConnectionErrorEventArgs(errorType));
        }
    }
}
