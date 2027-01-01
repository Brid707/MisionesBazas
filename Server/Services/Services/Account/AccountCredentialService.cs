using System;
using System.ServiceModel;
using System.ServiceModel.Channels;
using Application.Models;
using Application.Ports;
using Domain;
using Services.Contracts;
using Services.DataContracts;
using Services.Mapping;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Rules;
using AppModels = Application.Models;

namespace Services.Services
{
    /// <summary>Maps bounded external requests to purpose-specific workflows and returns sanitized outcomes.</summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class AccountCredentialService : IAccountCredentialService
    {
        private const string CryptographyUnavailableTemplate =
            "Account credential cryptography is unavailable. ExceptionType={ExceptionType}.";
        private const string DefaultLocalTestOrigin = "local-test";

        private readonly IAccountCredentialUseCase _coordinator;
        private readonly ILoggerService _logger;
        private readonly AccountCredentialAdmissionGate _admission = new AccountCredentialAdmissionGate();

        public AccountCredentialService(IAccountCredentialUseCase coordinator, ILoggerService logger)
        {
            _coordinator = coordinator;
            _logger = logger;
        }

        public AccountCredentialNotice RegisterPendingAccount(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.RegisterPendingAccount(request, ReadOrigin()));
        }

        public AccountCredentialNotice RequestRegistrationVerification(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.RequestRegistrationVerification(request, ReadOrigin()));
        }

        public AccountCredentialNotice RequestPasswordRecovery(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.RequestRecovery(request, ReadOrigin()));
        }

        public AccountCredentialNotice ResendRegistrationCode(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.ResendCode(request, ReadOrigin(), true));
        }

        public AccountCredentialNotice ResendRecoveryCode(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.ResendCode(request, ReadOrigin(), false));
        }

        public AccountCredentialNotice ConfirmRegistrationEmail(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.ConfirmCode(request, true));
        }

        public AccountCredentialNotice ConfirmRecoveryCode(AccountCredentialSubmission submission)
        {
            return Execute(submission, request => _coordinator.ConfirmCode(request, false));
        }

        public AccountCredentialNotice ResetPassword(AccountCredentialSubmission submission)
        {
            return Execute(submission, _coordinator.ResetPassword, true);
        }

        public AccountCredentialNotice ChangeOwnPassword(AccountCredentialSubmission submission)
        {
            return Execute(submission, _coordinator.ChangeOwnPassword, true);
        }

        private AccountCredentialNotice Execute(AccountCredentialSubmission submission,
            Func<AccountCredentialRequest, AccountCredentialOutcome> operation, bool isPasswordUpdate = false)
        {
            AccountCredentialOutcome outcome = AccountCredentialOutcome.CreateRejected(
                AppModels.AccountCredentialStatus.InvalidInput);
            try
            {
                if (_admission.HasAdmittedRequest())
                {
                    if (IsPayloadBounded(submission))
                    {
                        outcome = operation(MapRequest(submission));
                    }
                }
                else
                {
                    outcome = AccountCredentialOutcome.CreateRejected(AppModels.AccountCredentialStatus.RetryLater);
                }
            }
            catch (AccountCredentialStorageException)
            {
                outcome = CreateFailureOutcome(isPasswordUpdate);
            }
            catch (UserAccountStorageException)
            {
                // The repository has recorded the sanitized storage failure and retained its cause.
                outcome = CreateFailureOutcome(isPasswordUpdate);
            }
            catch (ChatModerationPersistenceException)
            {
                // The authorization repository has logged the failure; never bypass the account check.
                outcome = CreateFailureOutcome(isPasswordUpdate);
            }
            catch (AccountCredentialCryptographyException ex)
            {
                _logger.Warning(CryptographyUnavailableTemplate,
                    ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                outcome = CreateFailureOutcome(isPasswordUpdate);
            }
            catch (TimeoutException)
            {
                _logger.Warning("Account credential operation timed out; result may be unconfirmed.");
                outcome = CreateFailureOutcome(isPasswordUpdate);
            }

            return new AccountCredentialNotice
            {
                Status = AccountCredentialStatusMapper.MapStatus(outcome.Status),
                ChallengeId = outcome.ChallengeId,
                MaskedEmail = outcome.MaskedEmail,
                PasswordResetAuthorizationToken = outcome.PasswordResetAuthorizationToken,
                NextResendAllowedAtUtc = outcome.NextResendAllowedAtUtc
            };
        }

        private static AccountCredentialOutcome CreateFailureOutcome(bool isPasswordUpdate)
        {
            return AccountCredentialOutcome.CreateRejected(isPasswordUpdate
                ? AppModels.AccountCredentialStatus.PasswordUpdateUnconfirmed
                : AppModels.AccountCredentialStatus.Unavailable);
        }

        private static bool IsPayloadBounded(AccountCredentialSubmission submission)
        {
            return submission != null && AreIdentityFieldsBounded(submission) &&
                AreCredentialFieldsBounded(submission);
        }

        private static bool AreIdentityFieldsBounded(AccountCredentialSubmission submission)
        {
            return (submission.Email?.Length ?? 0) <= AccountCredentialRules.MaximumEmailLength && (
                submission.Username?.Length ?? 0) <= UserAccountRules.MaximumUsernameLength && (
                submission.EmailCultureName?.Length ?? 0) <= AccountCredentialRules.MaximumEmailCultureNameLength;
        }

        private static bool AreCredentialFieldsBounded(AccountCredentialSubmission submission)
        {
            return (submission.NewPassword?.Length ?? 0) <= AccountCredentialRules.MaximumPasswordLength && (
                submission.CurrentPassword?.Length ?? 0) <= AccountCredentialRules.MaximumPasswordLength && (
                submission.VerificationCode?.Length ?? 0) <= AccountCredentialRules.VerificationCodeDigitCount && (
                submission.PasswordResetAuthorizationToken?.Length ?? 0) <=
                    AccountCredentialRules.MaximumResetAuthorizationTokenLength &&
                (submission.AccountSessionToken?.Length ?? 0) <=
                    AccountCredentialRules.MaximumAccountSessionTokenLength;
        }

        private static AccountCredentialRequest MapRequest(AccountCredentialSubmission submission)
        {
            return new AccountCredentialRequest
            {
                Email = submission.Email?.Trim(),
                Username = submission.Username?.Trim(),
                CurrentPassword = submission.CurrentPassword,
                NewPassword = submission.NewPassword,
                EmailCultureName = submission.EmailCultureName,
                ChallengeId = submission.ChallengeId,
                VerificationCode = submission.VerificationCode,
                PasswordResetAuthorizationToken = submission.PasswordResetAuthorizationToken,
                AccountSessionToken = submission.AccountSessionToken
            };
        }

        private static string ReadOrigin()
        {
            string origin = DefaultLocalTestOrigin;
            MessageProperties properties = OperationContext.Current?.IncomingMessageProperties;
            if (properties != null && properties.ContainsKey(RemoteEndpointMessageProperty.Name))
            {
                origin = ((RemoteEndpointMessageProperty)properties[RemoteEndpointMessageProperty.Name]).Address;
            }

            return origin;
        }
    }
}
