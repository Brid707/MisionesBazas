using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.Contracts;
using Services.DataContracts;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    /// <summary>
    /// Implements the <see cref="IAccountManagementService"/> WCF contract for user registration and account
    /// operations.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class AccountManagementService : IAccountManagementService
    {
        private const int ErrorCodeValidationFailed = 101;
        private const int ErrorCodeInternalFault = 201;
        private const int ErrorCodeAccountCredentialClientRequired = 1024;

        private const string MessageNullPayload = "User registration payload cannot be null.";
        private const string MessageUnexpectedFault = "An unexpected server fault occurred while processing" +
            " registration.";
        private const string MessageAccountCredentialClientRequired = "AccountCredentialClientRequired";

        private const string RegisterUserNullPayloadTemplate =
            "User registration request rejected: payload is null.";
        private const string UnexpectedRegistrationFaultTemplate =
            "Unexpected server fault during registration for username {Username} (Email: [redacted]).";

        private readonly IAccountDeletionUseCase _accountDeletionUseCase;
        private readonly IAccountManagementUseCase _accountManagementUseCase;
        private readonly ILoggerService _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="AccountManagementService"/> class with the account use case.
        /// </summary>
        /// <param name="accountManagementUseCase">The use case orchestrating account operations.</param>
        /// <param name="logger">The logger used to record service operations and faults.</param>
        public AccountManagementService(IAccountManagementUseCase accountManagementUseCase, ILoggerService logger,
            IAccountDeletionUseCase accountDeletionUseCase = null)
        {
            _accountDeletionUseCase = accountDeletionUseCase;
            _accountManagementUseCase = accountManagementUseCase;
            _logger = logger;
        }

        /// <inheritdoc />
        public OperationResult RegisterUser(UserRegistration user)
        {
            return new OperationResult
            {
                IsSuccess = false,
                ErrorCode = ErrorCodeAccountCredentialClientRequired,
                Message = MessageAccountCredentialClientRequired
            };
        }

        public DataContracts.AccountDeletionStatus DeleteOwnAccount(DataContracts.AccountDeletionRequest request)
        {
            Application.Models.AccountDeletionStatus status = Application.Models.AccountDeletionStatus.Unavailable;
            if (_accountDeletionUseCase != null)
            {
                status = _accountDeletionUseCase.DeleteOwnAccount(request == null ? null :
                    new Application.Models.AccountDeletionRequest
                    {
                        AccountSessionToken = request.AccountSessionToken,
                        CurrentPasswordHash = request.CurrentPasswordHash
                    });
            }

            return MapDeletionStatus(status);
        }

        private static DataContracts.AccountDeletionStatus MapDeletionStatus(
            Application.Models.AccountDeletionStatus status)
        {
            DataContracts.AccountDeletionStatus mappedStatus;
            switch (status)
            {
                case Application.Models.AccountDeletionStatus.Deleted:
                    mappedStatus = DataContracts.AccountDeletionStatus.Deleted;
                    break;
                case Application.Models.AccountDeletionStatus.AuthenticationRequired:
                    mappedStatus = DataContracts.AccountDeletionStatus.AuthenticationRequired;
                    break;
                case Application.Models.AccountDeletionStatus.InvalidPassword:
                    mappedStatus = DataContracts.AccountDeletionStatus.InvalidPassword;
                    break;
                case Application.Models.AccountDeletionStatus.ActiveParticipation:
                    mappedStatus = DataContracts.AccountDeletionStatus.ActiveParticipation;
                    break;
                case Application.Models.AccountDeletionStatus.InvalidRequest:
                    mappedStatus = DataContracts.AccountDeletionStatus.InvalidRequest;
                    break;
                case Application.Models.AccountDeletionStatus.ResultUnconfirmed:
                    mappedStatus = DataContracts.AccountDeletionStatus.ResultUnconfirmed;
                    break;
                default:
                    mappedStatus = DataContracts.AccountDeletionStatus.Unavailable;
                    break;
            }

            return mappedStatus;
        }

        private OperationResult HandleRegistrationFault(Exception ex, UserRegistration user)
        {
            _logger.Error(ex, UnexpectedRegistrationFaultTemplate);
            return new OperationResult
            {
                IsSuccess = false,
                ErrorCode = ErrorCodeInternalFault,
                Message = MessageUnexpectedFault
            };
        }
    }
}
