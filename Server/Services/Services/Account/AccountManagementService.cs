using System.ServiceModel;
using System;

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

        private const string MessageNullPayload = "User registration payload cannot be null.";
        private const string MessageUnexpectedFault = "An unexpected server fault occurred while processing" +
            " registration.";

        private const string RegisterUserNullPayloadTemplate =
            "User registration request rejected: payload is null.";
        private const string UnexpectedRegistrationFaultTemplate =
            "Unexpected server fault during registration for username {Username} (Email: [redacted]).";

        private readonly IAccountManagementUseCase _accountManagementUseCase;
        private readonly ILoggerService _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="AccountManagementService"/> class with the account use case.
        /// </summary>
        /// <param name="accountManagementUseCase">The use case orchestrating account operations.</param>
        /// <param name="logger">The logger used to record service operations and faults.</param>
        public AccountManagementService(IAccountManagementUseCase accountManagementUseCase, ILoggerService logger)
        {
            _accountManagementUseCase = accountManagementUseCase ??
                throw new ArgumentNullException(nameof(accountManagementUseCase));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public OperationResult RegisterUser(UserRegister user)
        {
            return new OperationResult
            {
                IsSuccess = false, ErrorCode = 1024, Message = "AccountCredentialClientRequired"
            };
        }

        private OperationResult HandleRegistrationFault(Exception ex, UserRegister user)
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
