using System;

using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application.UseCases
{
    /// <summary>
    /// Coordinates user account registration and deactivation workflows against the persistence port.
    /// </summary>
    public sealed class AccountManagementUseCase : IAccountManagementUseCase
    {
        private const int ErrorCodeSuccess = 0;
        private const int ErrorCodePermanentlyBlockedEmail = 1022;
        private const int ErrorCodeValidationFailed = 101;
        private const int ErrorCodeEmailAlreadyRegistered = 1019;
        private const int ErrorCodeUsernameAlreadyRegistered = 1020;
        private const int ErrorCodePersistenceFailure = 201;

        private const byte ActiveUserStatus = 1;

        private const string MessageSuccess = "User registered successfully.";
        private const string MessageValidationFailed = "One or more registration fields failed validation.";
        private const string MessageEmailAlreadyRegistered = "The provided email is already registered.";
        private const string MessageUsernameAlreadyRegistered = "The provided username is already registered.";
        private const string MessagePersistenceFailure = "A database error occurred while registering the user.";
        private const string MessageEmailPermanentlyBlocked = "AccountEmailPermanentlyBlocked";

        private const string MessageDeactivationSuccess = "User account deactivated successfully.";
        private const string MessageDeactivationValidationFailed = "Invalid user identifier provided for deactivation.";
        private const string MessageDeactivationNotFound = "No active account found for the provided identifier.";
        private const string MessageDeactivationPersistenceFailure =
            "A database error occurred while deactivating the user account.";

        private const string RegistrationValidationFailedTemplate =
            "Account registration rejected due to invalid input fields for username {Username}.";
        private const string RegistrationRejectedPermanentlyBlockedEmailTemplate =
            "Account registration rejected because email {Email} is permanently restricted.";
        private const string RegistrationRejectedEmailAlreadyRegisteredTemplate =
            "Account registration rejected because email {Email} is already registered.";
        private const string RegistrationRejectedUsernameAlreadyRegisteredTemplate =
            "Account registration rejected because username {Username} is already registered.";
        private const string RegistrationAbortedPersistenceFailureTemplate =
            "Account registration aborted for username {Username} (Email: {Email}) due to database failure.";
        private const string UserRegisteredSuccessfullyTemplate =
            "User account {Username} registered successfully with identifier {UserId}.";

        private const string DeactivationValidationFailedTemplate =
            "Account deactivation rejected due to invalid user identifier {UserId}.";
        private const string DeactivationAccountNotFoundTemplate =
            "Account deactivation failed: no active account found for identifier {UserId}.";
        private const string DeactivationAbortedPersistenceFailureTemplate =
            "Account deactivation aborted for user identifier {UserId} due to database failure.";
        private const string UserDeactivatedSuccessfullyTemplate =
            "User account with identifier {UserId} deactivated successfully.";

        private readonly IUserRepository _userRepository;
        private readonly IBlockedAccountEmailRepository _blockedAccountEmailRepository;
        private readonly ILoggerService _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="AccountManagementUseCase"/> class with the user repository.
        /// </summary>
        /// <param name="userRepository">The secondary port for user data persistence.</param>
        /// <param name="blockedAccountEmailRepository">The persistent restriction check
        /// for registration emails.</param>
        /// <param name="logger">The logger used to record account registration events and failures.</param>
        public AccountManagementUseCase(IUserRepository userRepository,
            IBlockedAccountEmailRepository blockedAccountEmailRepository,
            ILoggerService logger)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _blockedAccountEmailRepository = blockedAccountEmailRepository;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public UserRegistrationOutcome RegisterUser(string username, string email, string passwordHash)
        {
            UserRegistrationOutcome registrationOutcome;

            string normalizedUsername = username?.Trim() ?? string.Empty;
            string normalizedEmail = email?.Trim() ?? string.Empty;
            string normalizedPasswordHash = passwordHash?.Trim() ?? string.Empty;

            if (!IsInputValid(normalizedUsername, normalizedEmail, normalizedPasswordHash))
            {
                _logger.Warning(RegistrationValidationFailedTemplate, normalizedUsername);
                registrationOutcome = CreateRegistrationOutcome(
                    false, ErrorCodeValidationFailed, MessageValidationFailed);
            }
            else
            {
                registrationOutcome = ProcessRegistration(normalizedUsername, normalizedEmail, normalizedPasswordHash);
            }

            return registrationOutcome;
        }

        private bool IsInputValid(string username, string email, string passwordHash)
        {
            return UserAccountRules.IsUsernameValid(username) &&
                   UserAccountRules.IsEmailValid(email) &&
                   UserAccountRules.IsPasswordHashValid(passwordHash);
        }

        private UserRegistrationOutcome ProcessRegistration(string username, string email, string passwordHash)
        {
            UserRegistrationOutcome registrationOutcome;

            try
            {
                if (_blockedAccountEmailRepository.IsAccountEmailPermanentlyBlocked(email))
                {
                    _logger.Warning(RegistrationRejectedPermanentlyBlockedEmailTemplate, email);
                    registrationOutcome = CreateRegistrationOutcome(
                        false, ErrorCodePermanentlyBlockedEmail, MessageEmailPermanentlyBlocked);
                }
                else
                {
                    registrationOutcome = RegisterUnblockedEmail(username, email, passwordHash);
                }
            }
            catch (InvalidOperationException)
            {
                _logger.Warning(RegistrationAbortedPersistenceFailureTemplate, username, email);
                registrationOutcome = CreateRegistrationOutcome(
                    false, ErrorCodePersistenceFailure, MessagePersistenceFailure);
            }

            return registrationOutcome;
        }

        private UserRegistrationOutcome RegisterUnblockedEmail(string username, string email, string passwordHash)
        {
            UserRegistrationOutcome registrationOutcome;
            if (_userRepository.GetUserByEmail(email) != null)
            {
                _logger.Warning(RegistrationRejectedEmailAlreadyRegisteredTemplate, email);
                registrationOutcome = CreateRegistrationOutcome(
                    false, ErrorCodeEmailAlreadyRegistered, MessageEmailAlreadyRegistered);
            }
            else if (_userRepository.GetUserByUsername(username) != null)
            {
                _logger.Warning(RegistrationRejectedUsernameAlreadyRegisteredTemplate, username);
                registrationOutcome = CreateRegistrationOutcome(false, ErrorCodeUsernameAlreadyRegistered,
                    MessageUsernameAlreadyRegistered);
            }
            else
            {
                registrationOutcome = PersistNewUser(username, email, passwordHash);
            }

            return registrationOutcome;
        }

        private UserRegistrationOutcome PersistNewUser(string username, string email, string passwordHash)
        {
            UserAccount newUser = new UserAccount
            {
                Username = username,
                Email = email,
                PasswordHash = passwordHash,
                Status = ActiveUserStatus,
                CreatedAt = DateTime.UtcNow
            };

            int createdUserId = _userRepository.CreateUser(newUser, username);
            _logger.Information(UserRegisteredSuccessfullyTemplate, username, createdUserId);
            UserRegistrationOutcome registrationOutcome = CreateRegistrationOutcome(
                true, ErrorCodeSuccess, MessageSuccess);
            registrationOutcome.CreatedUserId = createdUserId;
            return registrationOutcome;
        }

        private static UserRegistrationOutcome CreateRegistrationOutcome(bool isSuccess, int errorCode, string message)
        {
            return new UserRegistrationOutcome
            {
                IsSuccess = isSuccess,
                ErrorCode = errorCode,
                Message = message
            };
        }

        /// <inheritdoc />
        public UserDeactivationOutcome DeactivateAccount(int userId)
        {
            if (userId <= 0)
            {
                _logger.Warning(DeactivationValidationFailedTemplate, userId);
                return CreateDeactivationOutcome(false, ErrorCodeValidationFailed, MessageDeactivationValidationFailed);
            }

            try
            {
                bool wasDeactivated = _userRepository.DeactivateAccount(userId);
                if (!wasDeactivated)
                {
                    _logger.Warning(DeactivationAccountNotFoundTemplate, userId);
                    return CreateDeactivationOutcome(false, ErrorCodeValidationFailed, MessageDeactivationNotFound);
                }

                _logger.Information(UserDeactivatedSuccessfullyTemplate, userId);
                return CreateDeactivationOutcome(true, ErrorCodeSuccess, MessageDeactivationSuccess);
            }
            catch (InvalidOperationException)
            {
                _logger.Warning(DeactivationAbortedPersistenceFailureTemplate, userId);
                return CreateDeactivationOutcome(false, ErrorCodePersistenceFailure,
                    MessageDeactivationPersistenceFailure);
            }
        }

        private static UserDeactivationOutcome CreateDeactivationOutcome(bool isSuccess, int errorCode, string message)
        {
            return new UserDeactivationOutcome
            {
                IsSuccess = isSuccess,
                ErrorCode = errorCode,
                Message = message
            };
        }
    }
}
