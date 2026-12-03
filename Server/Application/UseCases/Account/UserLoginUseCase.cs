using System;

using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application
{
    /// <summary>
    /// Orchestrates authentication operations for users, implementing the <see cref="IUserLoginUseCase"/> port.
    /// </summary>
    public sealed class UserLoginUseCase : IUserLoginUseCase
    {
        private const string LoginRejectedInvalidParametersTemplate =
            "Authentication rejected due to missing or empty credentials.";
        private const string LoginRejectedUserNotFoundTemplate =
            "Authentication failed: no account exists with email [redacted].";
        private const string LoginRejectedInvalidCredentialsTemplate =
            "Authentication failed: invalid password credentials provided for email [redacted].";
        private const string UserAuthenticatedSuccessfullyTemplate =
            "User {Username} (id {UserId}) authenticated successfully.";

        private readonly IUserRepository _userRepository;
        private readonly IAccountCredentialRepository _credentialRepository;
        private readonly IAccountAccessPolicy _accountAccessPolicy;
        private readonly ISystemClock _systemClock;
        private readonly ILoggerService _logger;

        public UserLoginUseCase(UserLoginDependencies dependencies, ILoggerService logger)
        {
            _userRepository = dependencies.UserRepository;
            _credentialRepository = dependencies.CredentialRepository;
            _accountAccessPolicy = dependencies.AccountAccessPolicy;
            _systemClock = dependencies.SystemClock;
            _logger = logger;
        }

        public AuthenticatedUserData AuthenticateUser(string email, string passwordHash)
        {
            AuthenticatedUserData authenticatedUser = null;

            if (IsValidParameter(email) && IsValidParameter(passwordHash))
            {
                UserAccount user = _userRepository.GetUserByEmail(email);
                authenticatedUser = EvaluatePasswordMatchedAccount(user, passwordHash);
            }
            else
            {
                _logger.Warning(LoginRejectedInvalidParametersTemplate);
            }

            return authenticatedUser;
        }

        public LoginAuthenticationOutcome AuthenticateSession(string email, string passwordHash)
        {
            LoginAuthenticationOutcome outcome = new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.InvalidCredentials
            };

            AuthenticatedUserData user = AuthenticateUser(email, passwordHash);
            if (user != null)
            {
                outcome = EvaluateAuthenticatedAccountAccess(user);
            }

            return outcome;
        }

        public bool IsLoginSuccessful(string email, string passwordHash)
        {
            AuthenticatedUserData user = AuthenticateUser(email, passwordHash);
            return user != null && user.IsEmailVerified;
        }

        private LoginAuthenticationOutcome EvaluateAuthenticatedAccountAccess(AuthenticatedUserData user)
        {
            LoginAuthenticationOutcome outcome = new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.EmailVerificationRequired,
                User = user
            };

            if (user.IsEmailVerified)
            {
                string accountSessionToken = _accountAccessPolicy.CreateAllowedAccountSession(user.IdUser);
                if (!string.IsNullOrEmpty(accountSessionToken))
                {
                    outcome.Status = LoginAuthenticationStatus.Succeeded;
                    outcome.AccountSessionToken = accountSessionToken;
                }
                else
                {
                    ChatAccountInfractionState banState = _accountAccessPolicy.GetAccountBanState(user.IdUser);
                    outcome.Status = LoginAuthenticationStatus.AccountBanned;
                    outcome.IsPermanentBan = banState.IsChatAccountPermanentlyBanned;
                    outcome.BanEndsAtUtc = banState.ChatAccountBanEndsAtUtc;
                    outcome.EvaluatedAtUtc = _systemClock.UtcNow;
                }
            }

            return outcome;
        }

        private AuthenticatedUserData EvaluatePasswordMatchedAccount(UserAccount user, string passwordHash)
        {
            AuthenticatedUserData authenticatedUser = null;
            if (user == null)
            {
                _logger.Warning(LoginRejectedUserNotFoundTemplate);
            }
            else if (!string.Equals(user.PasswordHash, passwordHash, StringComparison.OrdinalIgnoreCase))
            {
                _logger.Warning(LoginRejectedInvalidCredentialsTemplate);
            }
            else
            {
                authenticatedUser = CreatePasswordMatchedAccount(user);
            }

            return authenticatedUser;
        }

        private AuthenticatedUserData CreatePasswordMatchedAccount(UserAccount user)
        {
            bool isEmailVerified = _credentialRepository.IsEmailVerified(user.IdUser);
            if (isEmailVerified)
            {
                _userRepository.UpdateLastLogin(user.IdUser);
                _logger.Information(UserAuthenticatedSuccessfullyTemplate, user.Username, user.IdUser);
            }

            return new AuthenticatedUserData
            {
                IdUser = user.IdUser,
                Username = user.Username,
                Email = user.Email,
                IsEmailVerified = isEmailVerified
            };
        }

        private static bool IsValidParameter(string parameter)
        {
            return !string.IsNullOrWhiteSpace(parameter);
        }
    }
}
