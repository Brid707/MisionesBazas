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
        private readonly IAccountDeletionUseCase _accountDeletionUseCase;

        /// <summary>
        /// Initializes a new instance of the <see cref="AccountManagementService"/> class with the account use case.
        /// </summary>
        /// <param name="accountManagementUseCase">The use case orchestrating account operations.</param>
        /// <param name="logger">The logger used to record service operations and faults.</param>
        public AccountManagementService(IAccountManagementUseCase accountManagementUseCase, ILoggerService logger,
            IAccountDeletionUseCase accountDeletionUseCase = null)
        {
            _accountDeletionUseCase = accountDeletionUseCase;
        }

        /// <inheritdoc />
        public AccountOperationResult RegisterUser(UserRegistration user)
        {
            return new AccountOperationResult
            {
                IsSuccess = false,
                FailureReason = DataContracts.AccountOperationFailureReason.AccountCredentialClientRequired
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
    }
}
