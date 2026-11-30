using System;

using Application.Models;
using Application.Ports;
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

        private const byte ActiveUserStatus = 1;

        private readonly IUserRepository _userRepository;
        private readonly IAccountCredentialRepository _credentialRepository;
        private readonly ILoggerService _logger;

        public UserLoginUseCase(IUserRepository userRepository, ILoggerService logger,
            IAccountCredentialRepository credentialRepository)
        {
            if (userRepository == null)
            {
                throw new ArgumentNullException(nameof(userRepository));
            }

            _userRepository = userRepository;
            _credentialRepository = credentialRepository;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

        public bool IsLoginSuccessful(string email, string passwordHash)
        {
            AuthenticatedUserData user = AuthenticateUser(email, passwordHash);
            return user != null && user.IsEmailVerified;
        }

        private bool IsValidParameter(string parameter)
        {
            return !string.IsNullOrWhiteSpace(parameter);
        }
    }
}
