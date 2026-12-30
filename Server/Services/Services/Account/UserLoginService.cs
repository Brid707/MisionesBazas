using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Domain;
using Services.Contracts;
using Services.DataContracts;
using Services.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    /// <summary>
    /// Service implementation for user authentication and login operations via WCF.
    /// </summary>
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public sealed class UserLoginService : IUserLoginService
    {
        private const string LoginSuccessMessage = "Login successful.";
        private const string InvalidCredentialsMessage = "Invalid email or password.";
        private const string MessageEmailVerificationRequired = "EmailVerificationRequired";
        private const string MessageStorageUnavailable = "ChatStorageUnavailable";
        private const string MessageChatAccountBanned = "ChatAccountBanned";

        private const string LoginPersistenceFailureTemplate =
            "Storage error occurred during authentication for email [redacted].";
        private const string LoginCallbackCommunicationFailureTemplate =
            "Login callback communication faulted for email [redacted].";
        private const string LoginCallbackTimeoutFailureTemplate =
            "Login callback timed out for email [redacted].";

        private readonly IUserLoginUseCase _userLoginUseCase;
        private readonly IGuestParticipantCredentialRegistry _guestCredentialRegistry;
        private readonly ILoggerService _logger;
        private readonly Action<bool, string, User> _notifyLoginResult;

        public UserLoginService(UserLoginServiceDependencyContext dependencies, ILoggerService logger)
            : this(dependencies, logger, NotifyCurrentCallback)
        {
        }

        internal UserLoginService(UserLoginServiceDependencyContext dependencies, ILoggerService logger,
            Action<bool, string, User> notifyLoginResult)
        {
            _userLoginUseCase = dependencies.UserLoginUseCase;
            _guestCredentialRegistry = dependencies.GuestCredentialRegistry;
            _logger = logger;
            _notifyLoginResult = notifyLoginResult;
        }

        public void Login(string email, string password)
        {
            try
            {
                AuthenticateAndNotifyAccount(email, password);
            }
            catch (AccountCredentialStorageException)
            {
                NotifyLoginStorageFailure();
            }
            catch (ChatModerationPersistenceException ex)
            {
                _logger.Error(ex, LoginPersistenceFailureTemplate);
                NotifyLoginStorageFailure();
            }
            catch (UserAccountStorageException)
            {
                // The persistence adapter already logged a sanitized failure and retained its original cause.
                NotifyLoginStorageFailure();
            }
            catch (TimeoutException ex)
            {
                _logger.Error(ex, LoginPersistenceFailureTemplate);
                NotifyLoginStorageFailure();
            }
        }

        public User StartGuestSession()
        {
            GuestParticipantCredential guestCredential = _guestCredentialRegistry.ResolveOrIssueCredential(
                AccountSessionHeader.ReadCurrentAccountSessionToken());

            return new User
            {
                IdUser = guestCredential.GuestUserId,
                Username = GuestIdentityRules.BuildGuestUsername(guestCredential.GuestUserId),
                AccountSessionToken = guestCredential.Value
            };
        }

        private void AuthenticateAndNotifyAccount(string email, string password)
        {
            LoginAuthenticationOutcome outcome = _userLoginUseCase.AuthenticateSession(email, password);
            bool isLoginSuccessful = outcome.Status == LoginAuthenticationStatus.Succeeded;
            string responseMessage = ResolveLoginResponseMessage(outcome.Status);
            User userDto = MapOutcomeUser(outcome);

            NotifyLoginResultSafely(isLoginSuccessful, responseMessage, userDto);
        }

        private void NotifyLoginStorageFailure()
        {
            NotifyLoginResultSafely(false, MessageStorageUnavailable, null);
        }

        private void NotifyLoginResultSafely(bool isLoginSuccessful, string responseMessage, User user)
        {
            try
            {
                _notifyLoginResult(isLoginSuccessful, responseMessage, user);
            }
            catch (CommunicationException)
            {
                _logger.Warning(LoginCallbackCommunicationFailureTemplate);
            }
            catch (TimeoutException)
            {
                _logger.Warning(LoginCallbackTimeoutFailureTemplate);
            }
        }

        private static void NotifyCurrentCallback(bool isLoginSuccessful, string responseMessage, User user)
        {
            OperationContext.Current?.GetCallbackChannel<IUserLoginCallback>()?
                .NotifyLoginResult(isLoginSuccessful, responseMessage, user);
        }

        private static string ResolveLoginResponseMessage(LoginAuthenticationStatus status)
        {
            string responseMessage;
            switch (status)
            {
                case LoginAuthenticationStatus.Succeeded:
                    responseMessage = LoginSuccessMessage;
                    break;
                case LoginAuthenticationStatus.EmailVerificationRequired:
                    responseMessage = MessageEmailVerificationRequired;
                    break;
                case LoginAuthenticationStatus.AccountBanned:
                    responseMessage = MessageChatAccountBanned;
                    break;
                default:
                    responseMessage = InvalidCredentialsMessage;
                    break;
            }

            return responseMessage;
        }

        private static User MapOutcomeUser(LoginAuthenticationOutcome outcome)
        {
            User userDto = null;
            if (outcome.Status == LoginAuthenticationStatus.Succeeded)
            {
                userDto = new User
                {
                    IdUser = outcome.User.IdUser,
                    Username = outcome.User.Username,
                    Email = outcome.User.Email,
                    AccountSessionToken = outcome.AccountSessionToken
                };
            }
            else if (outcome.Status == LoginAuthenticationStatus.AccountBanned)
            {
                ChatAccountBanType accountBanType = outcome.IsPermanentBan
                    ? ChatAccountBanType.Permanent
                    : ChatAccountBanType.Temporary;
                userDto = new User
                {
                    ChatAccountBanNotice = new ChatAccountBanNotice
                    {
                        ChatAccountBanType = accountBanType,
                        ChatAccountBanEndsAtUtc = outcome.BanEndsAtUtc,
                        EvaluatedAtUtc = outcome.EvaluatedAtUtc
                    }
                };
            }

            return userDto;
        }
    }
}
