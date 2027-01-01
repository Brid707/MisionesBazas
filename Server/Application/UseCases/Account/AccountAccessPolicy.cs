using System;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application
{
    /// <summary>
    /// Combines server-issued sessions with persisted account sanctions for account access decisions.
    /// </summary>
    public sealed class AccountAccessPolicy : IAccountAccessPolicy
    {
        private const int UnauthenticatedAccountUserId = 0;
        private const string SessionCreatedTemplate =
            "Account session created successfully for user {UserId}.";
        private const string SessionCreationRejectedBannedAccountTemplate =
            "Account session creation rejected because user {UserId} has an active ban.";
        private const string OperationRejectedBannedAccountTemplate =
            "Account operation rejected because user {UserId} has an active ban.";
        private const string SessionsRevokedTemplate =
            "Account sessions revoked for user {UserId}.";

        private readonly IAuthenticatedAccountSessionRegistry _accountSessionRegistry;
        private readonly IChatInfractionRepository _chatInfractionRepository;
        private readonly IUserRepository _userRepository;
        private readonly IAccountOperationLock _accountOperations;
        private readonly ISystemClock _systemClock;
        private readonly ILoggerService _logger;

        public AccountAccessPolicy(AccountAccessDependencyContext dependencies, ILoggerService logger)
        {
            _accountSessionRegistry = dependencies.AccountSessionRegistry;
            _chatInfractionRepository = dependencies.ChatInfractionRepository;
            _userRepository = dependencies.UserRepository;
            _accountOperations = dependencies.AccountOperations;
            _systemClock = dependencies.SystemClock;
            _logger = logger;
        }

        public ChatAccountInfractionState GetAccountBanState(int accountUserId)
        {
            return _chatInfractionRepository.GetAccountInfractionState(accountUserId);
        }

        public string CreateAllowedAccountSession(int accountUserId)
        {
            string accountSessionToken;
            if (_accountOperations == null)
            {
                accountSessionToken = null;
            }
            else
            {
                accountSessionToken = _accountOperations.ExecuteUnderAccountLock(accountUserId,
                    () => CreateSessionUnderAccountLock(accountUserId));
            }

            return accountSessionToken;
        }

        private string CreateSessionUnderAccountLock(int accountUserId)
        {
            string accountSessionToken = null;
            UserAccount account = _userRepository?.GetUserById(accountUserId);
            if (account != null &&
                !ChatInfractionRules.IsAccountBanned(
                _chatInfractionRepository.GetAccountInfractionState(accountUserId), _systemClock.UtcNow))
            {
                accountSessionToken = _accountSessionRegistry.CreateAccountSession(accountUserId, account.Username);
                _logger.Information(SessionCreatedTemplate, accountUserId);
            }
            else
            {
                _logger.Warning(SessionCreationRejectedBannedAccountTemplate, accountUserId);
            }

            return accountSessionToken;
        }

        public bool IsAccountOperationAllowed(int accountUserId, string accountSessionToken)
        {
            return accountUserId > UnauthenticatedAccountUserId &&
                ResolveAllowedAccountUserId(accountSessionToken) == accountUserId;
        }

        public int ResolveAllowedAccountUserId(string accountSessionToken)
        {
            return _accountSessionRegistry.ResolveAccountUserId(accountSessionToken);
        }

        public int ResolveUnbannedAccountUserId(string accountSessionToken)
        {
            int accountUserId = ResolveAllowedAccountUserId(accountSessionToken);
            if (accountUserId > UnauthenticatedAccountUserId && ChatInfractionRules.IsAccountBanned(
                _chatInfractionRepository.GetAccountInfractionState(accountUserId), _systemClock.UtcNow))
            {
                _logger.Warning(OperationRejectedBannedAccountTemplate, accountUserId);
                accountUserId = UnauthenticatedAccountUserId;
            }

            return accountUserId;
        }

        public void RevokeAccountSessions(int accountUserId)
        {
            _accountSessionRegistry.RevokeAccountSessions(accountUserId);
            _logger.Information(SessionsRevokedTemplate, accountUserId);
        }
    }
}
