using System;
using System.Linq;
using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Deletes only the authenticated account and its process-local authorizations and data.</summary>
    public sealed class AccountDeletionUseCase : IAccountDeletionUseCase
    {
        private const int PasswordHashCharacters = 64;
        private const string PersistenceFailureTemplate = "Account anonymization failed ({ExceptionType}).";
        private readonly AccountDeletionDependencyContext _dependencies;
        private readonly ILoggerService _logger;

        public AccountDeletionUseCase(AccountDeletionDependencyContext dependencies, ILoggerService logger)
        {
            _dependencies = dependencies;
            _logger = logger;
        }

        public AccountDeletionStatus DeleteOwnAccount(AccountDeletionRequest request)
        {
            AccountDeletionStatus status = AccountDeletionStatus.InvalidRequest;
            if (IsValidRequest(request))
            {
                status = DeleteAuthenticatedAccount(request);
            }

            return status;
        }

        private AccountDeletionStatus DeleteAuthenticatedAccount(AccountDeletionRequest request)
        {
            AccountDeletionStatus status = AccountDeletionStatus.AuthenticationRequired;
            int accountUserId = 0;
            try
            {
                accountUserId = _dependencies.AccountAccess.ResolveUnbannedAccountUserId(request.AccountSessionToken);
                if (accountUserId > 0)
                {
                    AccountAnonymizationOutcome receipt = _dependencies.Challenges.ExecuteUnderAccountLock(
                        accountUserId, () => DeleteUnderAccountLock(request, accountUserId));
                    status = receipt.Status;
                    if (status == AccountDeletionStatus.Deleted)
                    {
                        CompleteExternalCleanup(accountUserId, receipt);
                    }
                }
            }
            catch (AccountDeletionPersistenceException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                status = ex.HasCommitStarted
                    ? AccountDeletionStatus.ResultUnconfirmed : AccountDeletionStatus.Unavailable;
                if (ex.HasCommitStarted && accountUserId > 0)
                {
                    ForgetAccount(accountUserId);
                }
            }
            catch (ChatModerationPersistenceException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                status = AccountDeletionStatus.Unavailable;
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                status = AccountDeletionStatus.Unavailable;
            }

            return status;
        }

        private AccountAnonymizationOutcome DeleteUnderAccountLock(AccountDeletionRequest request, int accountUserId)
        {
            AccountAnonymizationOutcome receipt = AccountAnonymizationOutcome.CreateRejected(
                AccountDeletionStatus.AuthenticationRequired);
            if (_dependencies.AccountAccess.IsAccountOperationAllowed(accountUserId, request.AccountSessionToken))
            {
                receipt = AccountAnonymizationOutcome.CreateRejected(AccountDeletionStatus.ActiveParticipation);
                if (!_dependencies.Participation.HasActiveParticipation(accountUserId))
                {
                    receipt = _dependencies.Repository.AnonymizeAccount(accountUserId, request.CurrentPasswordHash);
                    if (receipt.Status == AccountDeletionStatus.Deleted)
                    {
                        ForgetAccount(accountUserId);
                    }
                }
            }

            return receipt;
        }

        private void ForgetAccount(int accountUserId)
        {
            _dependencies.LastKnownAccountData.RemoveAccount(accountUserId);
            _dependencies.AccountAccess.RevokeAccountSessions(accountUserId);
            _dependencies.Challenges.ExecuteUnderStateLock(() => InvalidateCredentials(accountUserId));
        }

        private void CompleteExternalCleanup(int accountUserId, AccountAnonymizationOutcome receipt)
        {
            try
            {
                _dependencies.ProfileImages.DeleteProfileImage(receipt.ProfileImageId);
            }
            catch (ProfileImageException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
            }
            _dependencies.Publisher.PublishAccountDeleted(accountUserId, receipt.AffectedAccountUserIds);
        }

        private void InvalidateCredentials(int accountUserId)
        {
            foreach (AccountEmailChallengeState challenge in _dependencies.Challenges.GetChallengesSnapshot()
                .Where(challenge => challenge.AccountUserId == accountUserId))
            {
                challenge.IsConsumed = true;
            }
            _dependencies.Challenges.RemoveResetAuthorizationsForAccount(accountUserId);
        }

        private static bool IsValidRequest(AccountDeletionRequest request)
        {
            return request != null && !string.IsNullOrWhiteSpace(request.AccountSessionToken) &&
                request.AccountSessionToken.Length <= AccountCredentialRules.MaximumAccountSessionTokenLength &&
                request.CurrentPasswordHash?.Length == PasswordHashCharacters &&
                request.CurrentPasswordHash.All(Uri.IsHexDigit);
        }
    }
}
