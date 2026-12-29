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
        private const byte ActiveUserStatus = 1;

        private const string RegistrationValidationFailedTemplate =
            "Account registration rejected due to invalid input fields for username {Username}.";
        private const string RegistrationRejectedPermanentlyBlockedEmailTemplate =
            "Account registration rejected because email [redacted] is permanently restricted.";
        private const string RegistrationRejectedEmailAlreadyRegisteredTemplate =
            "Account registration rejected because email [redacted] is already registered.";
        private const string RegistrationRejectedUsernameAlreadyRegisteredTemplate =
            "Account registration rejected because username {Username} is already registered.";
        private const string RegistrationAbortedPersistenceFailureTemplate =
            "Account registration aborted for username {Username} (Email: [redacted]) due to database failure.";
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
        private readonly ISystemClock _systemClock;
        private readonly ILoggerService _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="AccountManagementUseCase"/> class.
        /// </summary>
        /// <param name="dependencies">The persistence and clock ports required by account management.</param>
        /// <param name="logger">The logger used to record account registration events and failures.</param>
        public AccountManagementUseCase(AccountManagementDependencyContext dependencies, ILoggerService logger)
        {
            _userRepository = dependencies.UserRepository;
            _blockedAccountEmailRepository = dependencies.BlockedAccountEmailRepository;
            _systemClock = dependencies.SystemClock;
            _logger = logger;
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
                registrationOutcome = CreateFailedRegistrationOutcome(AccountOperationFailureReason.ValidationFailed);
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
                    _logger.Warning(RegistrationRejectedPermanentlyBlockedEmailTemplate);
                    registrationOutcome = CreateFailedRegistrationOutcome(
                        AccountOperationFailureReason.EmailPermanentlyBlocked);
                }
                else
                {
                    registrationOutcome = RegisterUnblockedEmail(username, email, passwordHash);
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, RegistrationAbortedPersistenceFailureTemplate, username);
                registrationOutcome = CreateFailedRegistrationOutcome(AccountOperationFailureReason.PersistenceFailure);
            }

            return registrationOutcome;
        }

        private UserRegistrationOutcome RegisterUnblockedEmail(string username, string email, string passwordHash)
        {
            UserRegistrationOutcome registrationOutcome;
            if (_userRepository.GetUserByEmail(email) != null)
            {
                _logger.Warning(RegistrationRejectedEmailAlreadyRegisteredTemplate);
                registrationOutcome = CreateFailedRegistrationOutcome(
                    AccountOperationFailureReason.EmailAlreadyRegistered);
            }
            else if (_userRepository.GetUserByUsername(username) != null)
            {
                _logger.Warning(RegistrationRejectedUsernameAlreadyRegisteredTemplate, username);
                registrationOutcome = CreateFailedRegistrationOutcome(
                    AccountOperationFailureReason.UsernameAlreadyRegistered);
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
                CreatedAt = _systemClock.UtcNow
            };

            int createdUserId = _userRepository.CreateUser(newUser, username);
            _logger.Information(UserRegisteredSuccessfullyTemplate, username, createdUserId);
            return UserRegistrationOutcome.CreateSucceeded(createdUserId);
        }

        private static UserRegistrationOutcome CreateFailedRegistrationOutcome(
            AccountOperationFailureReason failureReason)
        {
            return UserRegistrationOutcome.CreateFailed(failureReason);
        }

        /// <inheritdoc />
        public UserDeactivationOutcome DeactivateAccount(int userId)
        {
            UserDeactivationOutcome deactivationOutcome;

            if (userId <= 0)
            {
                _logger.Warning(DeactivationValidationFailedTemplate, userId);
                deactivationOutcome = CreateDeactivationOutcome(false, AccountOperationFailureReason.ValidationFailed);
            }
            else
            {
                deactivationOutcome = ExecuteAccountDeactivation(userId);
            }

            return deactivationOutcome;
        }

        private UserDeactivationOutcome ExecuteAccountDeactivation(int userId)
        {
            UserDeactivationOutcome deactivationOutcome;

            try
            {
                bool hasBeenDeactivated = _userRepository.HasDeactivatedAccount(userId);
                if (!hasBeenDeactivated)
                {
                    _logger.Warning(DeactivationAccountNotFoundTemplate, userId);
                    deactivationOutcome = CreateDeactivationOutcome(false,
                        AccountOperationFailureReason.ValidationFailed);
                }
                else
                {
                    _logger.Information(UserDeactivatedSuccessfullyTemplate, userId);
                    deactivationOutcome = CreateDeactivationOutcome(true, AccountOperationFailureReason.None);
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, DeactivationAbortedPersistenceFailureTemplate, userId);
                deactivationOutcome = CreateDeactivationOutcome(false,
                    AccountOperationFailureReason.PersistenceFailure);
            }

            return deactivationOutcome;
        }

        private static UserDeactivationOutcome CreateDeactivationOutcome(bool isSuccess,
            AccountOperationFailureReason failureReason)
        {
            return isSuccess
                ? UserDeactivationOutcome.CreateSucceeded()
                : UserDeactivationOutcome.CreateFailed(failureReason);
        }
    }
}
