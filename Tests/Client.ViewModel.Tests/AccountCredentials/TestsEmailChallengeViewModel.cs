using System;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsEmailChallengeViewModel
    {
        private const string CredentialErrorPrefix = "Credential_Error_";
        private const string ExpectedResendRequestedKey = "Credential_Message_ResendRequested";
        private const string InitialVerificationCode = "123456";
        private const string RetriedVerificationCode = "654321";
        private const string ResetAuthorizationToken = "fixture-reset-token";
        private const string CultureName = "en-US";
        private const string PlayerEmail = "player@example.com";

        private static readonly AccountCredentialClientStatus[] RejectedCodeStatuses =
        {
            AccountCredentialClientStatus.InvalidCode,
            AccountCredentialClientStatus.CodeExpired,
            AccountCredentialClientStatus.CodeUnavailable,
            AccountCredentialClientStatus.AttemptsExceeded,
            AccountCredentialClientStatus.Unavailable,
            AccountCredentialClientStatus.ConnectionFailed,
            AccountCredentialClientStatus.ConnectionTimeout,
            AccountCredentialClientStatus.ClientConfigurationInvalid
        };

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_ShowsFeedback(AccountCredentialClientStatus status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo(CredentialErrorPrefix + status));
            }
        }

        [TestCase(AccountCredentialClientStatus.InvalidCode, true)]
        [TestCase(AccountCredentialClientStatus.CodeExpired, false)]
        [TestCase(AccountCredentialClientStatus.CodeUnavailable, false)]
        [TestCase(AccountCredentialClientStatus.AttemptsExceeded, false)]
        [TestCase(AccountCredentialClientStatus.Unavailable, true)]
        [TestCase(AccountCredentialClientStatus.ConnectionFailed, true)]
        [TestCase(AccountCredentialClientStatus.ConnectionTimeout, true)]
        [TestCase(AccountCredentialClientStatus.ClientConfigurationInvalid, true)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_AppliesRetryPolicy(AccountCredentialClientStatus status,
            bool canRetry)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.EqualTo(canRetry));
            }
        }

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RejectedCode_DoesNotVerifyEmail(AccountCredentialClientStatus status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(viewModel.HasEmailBeenVerified, Is.False);
            }
        }

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ResendCodeCommand_RejectedCode_AllowsNewConfirmation(AccountCredentialClientStatus status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = RetriedVerificationCode;

                Assert.That(viewModel.ConfirmCodeCommand.CanExecute(null), Is.True);
            }
        }

        [TestCaseSource(nameof(RejectedCodeStatuses))]
        [Apartment(ApartmentState.STA)]
        public void ResendCodeCommand_RejectedCode_ShowsResendFeedback(AccountCredentialClientStatus status)
        {
            using (EmailChallengeViewModel viewModel = CreateModel(status))
            {
                viewModel.VerificationCode = InitialVerificationCode;
                viewModel.ConfirmCodeCommand.Execute(null);
                viewModel.ResendCodeCommand.Execute(null);

                viewModel.VerificationCode = RetriedVerificationCode;

                Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo(ExpectedResendRequestedKey));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCodeCommand_RecoveryCodeConfirmed_ClosesOnlyAfterReset(bool isSignInRequired)
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            var confirmationNotice = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.CodeConfirmed,
                PasswordResetAuthorizationToken = ResetAuthorizationToken
            };
            client.ExecuteAsync(AccountCredentialOperation.ConfirmRecoveryCode,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(confirmationNotice));
            IAccountCredentialDialogService dialogs = Substitute.For<IAccountCredentialDialogService>();
            dialogs.IsSignInRequiredAfterReset(ResetAuthorizationToken).Returns(isSignInRequired);
            bool hasRequestedClose = false;
            using (RecoverPasswordViewModel viewModel = new RecoverPasswordViewModel(
                new AccountCredentialUiContext
                {
                    Client = client,
                    Dialogs = dialogs
                }, new AccountEmailChallengeContext(new AccountCredentialResult
                {
                    ChallengeId = Guid.NewGuid()
                }, PlayerEmail, false)))
            {
                viewModel.CloseRequested += (_, __) => hasRequestedClose = true;
                viewModel.VerificationCode = InitialVerificationCode;

                viewModel.ConfirmCodeCommand.Execute(null);

                Assert.That(hasRequestedClose, Is.EqualTo(isSignInRequired));
            }
        }

        private static EmailChallengeViewModel CreateModel(AccountCredentialClientStatus confirmationStatus)
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            var confirmationNotice = new AccountCredentialResult
            {
                Status = confirmationStatus
            };
            var issuedNotice = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.ChallengeIssued,
                ChallengeId = Guid.NewGuid(),
                MaskedEmail = "***yer@example.com",
                NextResendAllowedAtUtc = DateTime.UtcNow.AddSeconds(-1)
            };
            client.ExecuteAsync(AccountCredentialOperation.ConfirmRegistrationEmail,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(confirmationNotice));
            client.ExecuteAsync(AccountCredentialOperation.ResendRegistrationCode,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(issuedNotice));
            var services = new AccountCredentialUiContext
            {
                Client = client,
                GetCultureName = () => CultureName
            };
            var context = new AccountEmailChallengeContext(new AccountCredentialResult
            {
                ChallengeId = Guid.NewGuid()
            }, PlayerEmail, true);
            return new EmailChallengeViewModel(services, context);
        }
    }
}
