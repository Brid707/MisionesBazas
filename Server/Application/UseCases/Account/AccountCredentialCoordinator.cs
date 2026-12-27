using System;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Coordinates separate purpose-bound email and password workflows using only application ports.</summary>
    public sealed class AccountCredentialCoordinator : IAccountCredentialUseCase
    {
        private const byte RegistrationPurpose = AccountCredentialRules.RegistrationVerificationPurpose;
        private const byte RecoveryPurpose = AccountCredentialRules.PasswordRecoveryPurpose;
        private readonly AccountCredentialDependencyContext _dependencies;
        private readonly AccountCredentialChallengePolicy _challengePolicy;
        private readonly ITransactionalEmailSender _emailSender;

        public AccountCredentialCoordinator(AccountCredentialDependencyContext dependencies,
            ITransactionalEmailSender emailSender)
        {
            _dependencies = dependencies;
            _challengePolicy = new AccountCredentialChallengePolicy(dependencies.Challenges, dependencies.SystemClock);
            _emailSender = emailSender;
        }

        public AccountCredentialOutcome RegisterPendingAccount(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("InvalidInput");
            if (IsEmailRequestValid(request) && UserAccountRules.IsUsernameValid(request.Username) &&
                AccountCredentialRules.IsPasswordValid(request.NewPassword))
            {
                outcome = RegisterValidatedAccount(request, origin);
            }

            return outcome;
        }

        private AccountCredentialOutcome RegisterValidatedAccount(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("Unavailable");
            if (_emailSender.IsConfigured)
            {
                outcome = AccountCredentialOutcome.CreateRejected("AccountUnavailable");
                if (!_dependencies.BlockedEmails.IsAccountEmailPermanentlyBlocked(request.Email))
                {
                    int createdUserId = _dependencies.Repository.RegisterPendingAccount(
                        new PendingAccountRegistration { Username = request.Username, Email = request.Email,
                        PasswordHash = _dependencies.Cryptography.ComputePasswordHash(request.NewPassword) });
                    if (createdUserId > 0)
                    {
                        outcome = IssueCode(request, origin, RegistrationPurpose);
                    }
                }
            }

            return outcome;
        }

        public AccountCredentialOutcome RequestRegistrationVerification(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("InvalidInput");
            if (IsEmailRequestValid(request))
            {
                outcome = IssueCode(request, origin, RegistrationPurpose);
            }

            return outcome;
        }

        public AccountCredentialOutcome RequestRecovery(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("InvalidInput");
            if (IsEmailRequestValid(request))
            {
                outcome = IssueCode(request, origin, RecoveryPurpose);
            }

            return outcome;
        }

        public AccountCredentialOutcome ResendCode(AccountCredentialRequest request, string origin, bool isRegistration)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("InvalidInput");
            if (IsEmailRequestValid(request))
            {
                outcome = IssueCode(request, origin, isRegistration ? RegistrationPurpose : RecoveryPurpose);
            }

            return outcome;
        }

        private AccountCredentialOutcome IssueCode(AccountCredentialRequest request, string origin, byte purpose)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("Unavailable");
            if (_emailSender.IsConfigured)
            {
                Guid challengeId = _dependencies.IdentifierGenerator.GenerateGuid();
                string code = _dependencies.Cryptography.GenerateVerificationCode();
                int? eligibleAccountUserId = _dependencies.Repository.FindEligibleAccountUserId(request.Email,
                    purpose == RegistrationPurpose);
                AccountEmailChallengeState state = _challengePolicy.IssueChallenge(
                    new AccountEmailChallengeIssue { ChallengeId = challengeId, Email = request.Email,
                    RecipientEmailDigest = EmailDigest(request.Email),
                    RequesterDigest = _dependencies.Cryptography.ComputeDigest("origin:" + origin),
                    VerificationCodeDigest = _dependencies.Cryptography.ComputeDigest(challengeId + ":" + code),
                    Purpose = purpose, RequestedAtUtc = _dependencies.SystemClock.UtcNow }, eligibleAccountUserId);
                outcome = CreateIssuedOutcome(request, code, state);
            }

            return outcome;
        }

        private AccountCredentialOutcome CreateIssuedOutcome(AccountCredentialRequest request, string code,
            AccountEmailChallengeState state)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("RetryLater");
            if (state != null)
            {
                bool isAccepted = _emailSender.HasEnqueued(
                    new TransactionalEmailMessage { ShouldSuppressDelivery = !state.AccountUserId.HasValue,
                    RecipientAddress = request.Email,
                    EmailCultureName = request.EmailCultureName, Purpose = state.Purpose,
                    VerificationCode = code });
                if (isAccepted)
                {
                    outcome = AccountCredentialOutcome.CreateIssued(state,
                        AccountCredentialRules.MaskEmail(request.Email));
                }
                else
                {
                    _challengePolicy.CancelChallenge(state.ChallengeId);
                    outcome = AccountCredentialOutcome.CreateRejected("Unavailable");
                }
            }

            return outcome;
        }

        public AccountCredentialOutcome ConfirmCode(AccountCredentialRequest request, bool isRegistration)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("InvalidCode");
            if (request != null && request.ChallengeId != Guid.Empty &&
                AccountCredentialRules.IsVerificationCodeValid(request.VerificationCode))
            {
                string resetToken = _dependencies.Cryptography.GenerateAuthorizationToken();
                EmailChallengeConfirmationResult confirmation = _challengePolicy.ConfirmChallenge(
                    new AccountEmailChallengeConfirmation { ChallengeId = request.ChallengeId,
                    Purpose = isRegistration ? RegistrationPurpose : RecoveryPurpose,
                    VerificationCodeDigest = _dependencies.Cryptography.ComputeDigest(request.ChallengeId + ":"
                    + request.VerificationCode),
                    ResetAuthorizationDigest = _dependencies.Cryptography.ComputeDigest(resetToken),
                    EvaluatedAtUtc = _dependencies.SystemClock.UtcNow },
                    _dependencies.Repository.HasMarkedEmailVerified);
                outcome = MapConfirmation(confirmation);
                if (confirmation == EmailChallengeConfirmationResult.Confirmed)
                {
                    outcome = isRegistration ? AccountCredentialOutcome.CreateCompleted("EmailVerified")
                        : AccountCredentialOutcome.CreateAuthorized(resetToken);
                }
            }

            return outcome;
        }

        private static AccountCredentialOutcome MapConfirmation(EmailChallengeConfirmationResult result)
        {
            string status;
            switch (result)
            {
                case EmailChallengeConfirmationResult.InvalidCode:
                    status = "InvalidCode";
                    break;
                case EmailChallengeConfirmationResult.Expired:
                    status = "CodeExpired";
                    break;
                case EmailChallengeConfirmationResult.AttemptsExceeded:
                    status = "AttemptsExceeded";
                    break;
                case EmailChallengeConfirmationResult.UnavailableCode:
                    status = "CodeUnavailable";
                    break;
                default:
                    status = "Unavailable";
                    break;
            }

            return AccountCredentialOutcome.CreateRejected(status);
        }

        public AccountCredentialOutcome ResetPassword(AccountCredentialRequest request)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("InvalidInput");
            if (request != null && AccountCredentialRules.IsPasswordValid(request.NewPassword) &&
                !string.IsNullOrEmpty(request.PasswordResetAuthorizationToken) &&
                request.PasswordResetAuthorizationToken.Length <=
                    AccountCredentialRules.MaximumResetAuthorizationTokenLength)
            {
                outcome = ReplacePassword(
                    new AccountPasswordReplacement
                    {
                        NewPasswordHash = _dependencies.Cryptography.ComputePasswordHash(request.NewPassword),
                        PasswordResetAuthorizationDigest = _dependencies.Cryptography.ComputeDigest(
                            request.PasswordResetAuthorizationToken)
                    });
            }

            return outcome;
        }

        public AccountCredentialOutcome ChangeOwnPassword(AccountCredentialRequest request)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("NotAllowed");
            if (request != null && AccountCredentialRules.IsPasswordValid(request.NewPassword) &&
                !string.IsNullOrEmpty(request.CurrentPassword) &&
                request.CurrentPassword.Length <= AccountCredentialRules.MaximumPasswordLength &&
                !string.IsNullOrEmpty(request.AccountSessionToken) &&
                request.AccountSessionToken.Length <= AccountCredentialRules.MaximumAccountSessionTokenLength)
            {
                int userId = _dependencies.AccountAccess.ResolveAllowedAccountUserId(request.AccountSessionToken);
                if (userId > 0)
                {
                    outcome = ReplacePassword(new AccountPasswordReplacement { AccountUserId = userId,
                        CurrentPasswordHash = _dependencies.Cryptography.ComputePasswordHash(
                        request.CurrentPassword), NewPasswordHash = _dependencies.Cryptography.ComputePasswordHash(
                        request.NewPassword) });
                }
            }

            return outcome;
        }

        private AccountCredentialOutcome ReplacePassword(AccountPasswordReplacement replacement)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected("NotAllowed");
            if (_challengePolicy.ReplacePassword(replacement, _dependencies.Repository.HasReplacedPassword))
            {
                _dependencies.AccountAccess.RevokeAccountSessions(replacement.AccountUserId);
                outcome = AccountCredentialOutcome.CreateCompleted("PasswordUpdated");
            }

            return outcome;
        }

        private byte[] EmailDigest(string email)
        {
            return _dependencies.Cryptography.ComputeDigest("email:" + email.Trim().ToUpperInvariant());
        }

        private static bool IsEmailRequestValid(AccountCredentialRequest request)
        {
            return request != null && AccountCredentialRules.IsEmailValid(request.Email) &&
                AccountCredentialRules.IsSupportedCulture(request.EmailCultureName);
        }
    }
}
