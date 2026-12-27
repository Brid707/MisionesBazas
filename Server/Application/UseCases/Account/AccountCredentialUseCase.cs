using System;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Coordinates separate purpose-bound email and password workflows using only application ports.</summary>
    public sealed class AccountCredentialUseCase : IAccountCredentialUseCase
    {
        private const int UnassignedAccountUserId = 0;
        private const byte RegistrationPurpose = AccountCredentialRules.RegistrationVerificationPurpose;
        private const byte RecoveryPurpose = AccountCredentialRules.PasswordRecoveryPurpose;
        private const string InvalidInputStatus = "InvalidInput";
        private const string UnavailableStatus = "Unavailable";
        private const string AccountUnavailableStatus = "AccountUnavailable";
        private const string RetryLaterStatus = "RetryLater";
        private const string InvalidCodeStatus = "InvalidCode";
        private const string EmailVerifiedStatus = "EmailVerified";
        private const string CodeExpiredStatus = "CodeExpired";
        private const string AttemptsExceededStatus = "AttemptsExceeded";
        private const string CodeUnavailableStatus = "CodeUnavailable";
        private const string NotAllowedStatus = "NotAllowed";
        private const string PasswordUpdatedStatus = "PasswordUpdated";
        private const string OriginDigestPrefix = "origin:";
        private const string EmailDigestPrefix = "email:";
        private const string DigestSeparator = ":";

        private readonly AccountCredentialDependencyContext _dependencies;
        private readonly AccountCredentialChallengePolicy _challengePolicy;
        private readonly ITransactionalEmailSender _emailSender;

        public AccountCredentialUseCase(AccountCredentialDependencyContext dependencies,
            ITransactionalEmailSender emailSender)
        {
            _dependencies = dependencies;
            _challengePolicy = new AccountCredentialChallengePolicy(dependencies.Challenges, dependencies.SystemClock);
            _emailSender = emailSender;
        }

        public AccountCredentialOutcome RegisterPendingAccount(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(InvalidInputStatus);
            if (IsEmailRequestValid(request) && UserAccountRules.IsUsernameValid(request.Username) &&
                AccountCredentialRules.IsPasswordValid(request.NewPassword))
            {
                outcome = RegisterValidatedAccount(request, origin);
            }

            return outcome;
        }

        private AccountCredentialOutcome RegisterValidatedAccount(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(UnavailableStatus);
            if (_emailSender.IsConfigured)
            {
                outcome = AccountCredentialOutcome.CreateRejected(AccountUnavailableStatus);
                if (!_dependencies.BlockedEmails.IsAccountEmailPermanentlyBlocked(request.Email))
                {
                    PendingAccountRegistration pendingRegistration = new PendingAccountRegistration
                    {
                        Username = request.Username,
                        Email = request.Email,
                        PasswordHash = _dependencies.Cryptography.ComputePasswordHash(request.NewPassword)
                    };
                    int createdUserId = _dependencies.Repository.RegisterPendingAccount(pendingRegistration);
                    if (createdUserId > UnassignedAccountUserId)
                    {
                        outcome = IssueCode(request, origin, RegistrationPurpose);
                    }
                }
            }

            return outcome;
        }

        public AccountCredentialOutcome RequestRegistrationVerification(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(InvalidInputStatus);
            if (IsEmailRequestValid(request))
            {
                outcome = IssueCode(request, origin, RegistrationPurpose);
            }

            return outcome;
        }

        public AccountCredentialOutcome RequestRecovery(AccountCredentialRequest request, string origin)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(InvalidInputStatus);
            if (IsEmailRequestValid(request))
            {
                outcome = IssueCode(request, origin, RecoveryPurpose);
            }

            return outcome;
        }

        public AccountCredentialOutcome ResendCode(AccountCredentialRequest request, string origin, bool isRegistration)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(InvalidInputStatus);
            if (IsEmailRequestValid(request))
            {
                outcome = IssueCode(request, origin, isRegistration ? RegistrationPurpose : RecoveryPurpose);
            }

            return outcome;
        }

        private AccountCredentialOutcome IssueCode(AccountCredentialRequest request, string origin, byte purpose)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(UnavailableStatus);
            if (_emailSender.IsConfigured)
            {
                Guid challengeId = _dependencies.IdentifierGenerator.GenerateGuid();
                string code = _dependencies.Cryptography.GenerateVerificationCode();
                int? eligibleAccountUserId = _dependencies.Repository.FindEligibleAccountUserId(request.Email,
                    purpose == RegistrationPurpose);
                AccountEmailChallengeIssue challengeIssue = new AccountEmailChallengeIssue
                {
                    ChallengeId = challengeId,
                    Email = request.Email,
                    RecipientEmailDigest = ComputeEmailDigest(request.Email),
                    RequesterDigest = _dependencies.Cryptography.ComputeDigest(OriginDigestPrefix + origin),
                    VerificationCodeDigest = ComputeVerificationCodeDigest(challengeId, code),
                    Purpose = purpose,
                    RequestedAtUtc = _dependencies.SystemClock.UtcNow
                };
                AccountEmailChallengeState state = _challengePolicy.IssueChallenge(challengeIssue,
                    eligibleAccountUserId);
                outcome = CreateIssuedOutcome(request, code, state);
            }

            return outcome;
        }

        private AccountCredentialOutcome CreateIssuedOutcome(AccountCredentialRequest request, string code,
            AccountEmailChallengeState state)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(RetryLaterStatus);
            if (state != null)
            {
                TransactionalEmailMessage emailMessage = new TransactionalEmailMessage
                {
                    ShouldSuppressDelivery = !state.AccountUserId.HasValue,
                    RecipientAddress = request.Email,
                    EmailCultureName = request.EmailCultureName,
                    Purpose = state.Purpose,
                    VerificationCode = code
                };
                bool isAccepted = _emailSender.HasEnqueued(emailMessage);
                if (isAccepted)
                {
                    outcome = AccountCredentialOutcome.CreateIssued(state,
                        AccountCredentialRules.MaskEmail(request.Email));
                }
                else
                {
                    _challengePolicy.CancelChallenge(state.ChallengeId);
                    outcome = AccountCredentialOutcome.CreateRejected(UnavailableStatus);
                }
            }

            return outcome;
        }

        public AccountCredentialOutcome ConfirmCode(AccountCredentialRequest request, bool isRegistration)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(InvalidCodeStatus);
            if (request != null && request.ChallengeId != Guid.Empty &&
                AccountCredentialRules.IsVerificationCodeValid(request.VerificationCode))
            {
                string resetToken = _dependencies.Cryptography.GenerateAuthorizationToken();
                AccountEmailChallengeConfirmation challengeConfirmation = new AccountEmailChallengeConfirmation
                {
                    ChallengeId = request.ChallengeId,
                    Purpose = isRegistration ? RegistrationPurpose : RecoveryPurpose,
                    VerificationCodeDigest = ComputeVerificationCodeDigest(request.ChallengeId,
                        request.VerificationCode),
                    ResetAuthorizationDigest = _dependencies.Cryptography.ComputeDigest(resetToken),
                    EvaluatedAtUtc = _dependencies.SystemClock.UtcNow
                };
                EmailChallengeConfirmationResult confirmation =
                    _challengePolicy.ConfirmChallenge(challengeConfirmation,
                        _dependencies.Repository.HasMarkedEmailVerified);
                outcome = MapConfirmation(confirmation);
                if (confirmation == EmailChallengeConfirmationResult.Confirmed)
                {
                    outcome = isRegistration
                        ? AccountCredentialOutcome.CreateCompleted(EmailVerifiedStatus)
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
                    status = InvalidCodeStatus;
                    break;
                case EmailChallengeConfirmationResult.Expired:
                    status = CodeExpiredStatus;
                    break;
                case EmailChallengeConfirmationResult.AttemptsExceeded:
                    status = AttemptsExceededStatus;
                    break;
                case EmailChallengeConfirmationResult.UnavailableCode:
                    status = CodeUnavailableStatus;
                    break;
                default:
                    status = UnavailableStatus;
                    break;
            }

            return AccountCredentialOutcome.CreateRejected(status);
        }

        public AccountCredentialOutcome ResetPassword(AccountCredentialRequest request)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(InvalidInputStatus);
            if (request != null && AccountCredentialRules.IsPasswordValid(request.NewPassword) &&
                !string.IsNullOrEmpty(request.PasswordResetAuthorizationToken) &&
                request.PasswordResetAuthorizationToken.Length <=
                    AccountCredentialRules.MaximumResetAuthorizationTokenLength)
            {
                AccountPasswordReplacement replacement = new AccountPasswordReplacement
                {
                    NewPasswordHash = _dependencies.Cryptography.ComputePasswordHash(request.NewPassword),
                    PasswordResetAuthorizationDigest = _dependencies.Cryptography.ComputeDigest(
                        request.PasswordResetAuthorizationToken)
                };
                outcome = ReplacePassword(replacement);
            }

            return outcome;
        }

        public AccountCredentialOutcome ChangeOwnPassword(AccountCredentialRequest request)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(NotAllowedStatus);
            if (request != null && AccountCredentialRules.IsPasswordValid(request.NewPassword) &&
                !string.IsNullOrEmpty(request.CurrentPassword) &&
                request.CurrentPassword.Length <= AccountCredentialRules.MaximumPasswordLength &&
                !string.IsNullOrEmpty(request.AccountSessionToken) &&
                request.AccountSessionToken.Length <= AccountCredentialRules.MaximumAccountSessionTokenLength)
            {
                int userId = _dependencies.AccountAccess.ResolveAllowedAccountUserId(request.AccountSessionToken);
                if (userId > UnassignedAccountUserId)
                {
                    AccountPasswordReplacement replacement = new AccountPasswordReplacement
                    {
                        AccountUserId = userId,
                        CurrentPasswordHash = _dependencies.Cryptography.ComputePasswordHash(request.CurrentPassword),
                        NewPasswordHash = _dependencies.Cryptography.ComputePasswordHash(request.NewPassword)
                    };
                    outcome = ReplacePassword(replacement);
                }
            }

            return outcome;
        }

        private AccountCredentialOutcome ReplacePassword(AccountPasswordReplacement replacement)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(NotAllowedStatus);
            if (_challengePolicy.HasReplacedPassword(replacement, _dependencies.Repository.HasReplacedPassword))
            {
                _dependencies.AccountAccess.RevokeAccountSessions(replacement.AccountUserId);
                outcome = AccountCredentialOutcome.CreateCompleted(PasswordUpdatedStatus);
            }

            return outcome;
        }

        private byte[] ComputeEmailDigest(string email)
        {
            return _dependencies.Cryptography.ComputeDigest(EmailDigestPrefix + email.Trim().ToUpperInvariant());
        }

        private byte[] ComputeVerificationCodeDigest(Guid challengeId, string verificationCode)
        {
            return _dependencies.Cryptography.ComputeDigest(challengeId + DigestSeparator + verificationCode);
        }

        private static bool IsEmailRequestValid(AccountCredentialRequest request)
        {
            return request != null && AccountCredentialRules.IsEmailValid(request.Email) &&
                AccountCredentialRules.IsSupportedCulture(request.EmailCultureName);
        }
    }
}
