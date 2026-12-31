using System;
using System.Threading;
using System.Threading.Tasks;

using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsPasswordRecoveryFailures
    {
        private const string Email = "pilot@example.com";
        private const string Password = "Replacement1!";
        private const string AuthorizationToken = "fixture-reset-permission";
        private IAccountCredentialClient _client;
        private IAccountCredentialDialogService _dialogs;
        private SynchronizationContext _previousContext;

        [SetUp]
        public void SetUp()
        {
            _previousContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            _client = Substitute.For<IAccountCredentialClient>();
            _dialogs = Substitute.For<IAccountCredentialDialogService>();
        }

        [TearDown]
        public void TearDown()
        {
            SynchronizationContext.SetSynchronizationContext(_previousContext);
        }

        [Test]
        public void SendCommand_NullResponse_ShowsUnavailable()
        {
            SetResponse(AccountCredentialOperation.RequestPasswordRecovery, null);
            using (var model = new ForgotPasswordViewModel(CreateServices()))
            {
                model.Email = Email;

                model.SendCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_Error_Unavailable"));
            }
        }

        [TestCase("Identifier")]
        [TestCase("MaskedEmail")]
        [TestCase("Cooldown")]
        public void SendCommand_IncompleteChallenge_DoesNotActivateRecovery(string missingField)
        {
            AccountCredentialResult notice = CreateChallenge();
            RemoveChallengeField(notice, missingField);
            SetResponse(AccountCredentialOperation.RequestPasswordRecovery, notice);
            using (var model = new ForgotPasswordViewModel(CreateServices()))
            {
                model.Email = Email;

                model.SendCommand.Execute(null);

                Assert.That(model.IsRecoveryChallengeActive, Is.False);
            }
        }

        [Test]
        public void SendCommand_NavigationFails_ShowsRecoverableFeedback()
        {
            SetResponse(AccountCredentialOperation.RequestPasswordRecovery, CreateChallenge());
            using (var model = new ForgotPasswordViewModel(CreateServices()))
            {
                model.Email = Email;
                model.EmailSubmitted += (_, __) => throw new AccountCredentialDialogException();

                model.SendCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_Error_RecoveryViewUnavailable"));
            }
        }

        [Test]
        public void SendCommand_NavigationFails_KeepsEmailEntryVisible()
        {
            SetResponse(AccountCredentialOperation.RequestPasswordRecovery, CreateChallenge());
            using (var model = new ForgotPasswordViewModel(CreateServices()))
            {
                model.Email = Email;
                model.EmailSubmitted += (_, __) => throw new AccountCredentialDialogException();

                model.SendCommand.Execute(null);

                Assert.That(model.IsEmailEntryVisible, Is.True);
            }
        }

        [Test]
        public void CloseCommand_RecoveryRequestPending_CancelsTransport()
        {
            CancellationToken transportToken = CancellationToken.None;
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            _client.ExecuteAsync(AccountCredentialOperation.RequestPasswordRecovery,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(callInfo =>
                {
                    transportToken = callInfo.ArgAt<CancellationToken>(2);
                    transportToken.Register(() => pending.TrySetCanceled());
                    return pending.Task;
                });
            using (var model = new ForgotPasswordViewModel(CreateServices()))
            {
                model.Email = Email;
                model.SendCommand.Execute(null);

                model.CloseCommand.Execute(null);

                Assert.That(transportToken.IsCancellationRequested, Is.True);
            }
        }

        [Test]
        public void SendCommand_ResponseAfterDisposal_DoesNotNotifyProperties()
        {
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            SetPendingRequest(AccountCredentialOperation.RequestPasswordRecovery, pending.Task);
            using (var model = new ForgotPasswordViewModel(CreateServices()))
            {
                model.Email = Email;
                model.SendCommand.Execute(null);
                model.Dispose();
                int notificationCount = 0;
                model.PropertyChanged += (_, __) => notificationCount++;

                pending.SetResult(CreateChallenge());

                Assert.That(notificationCount, Is.Zero);
            }
        }

        [Test]
        public void ConfirmCommand_NullResetReply_MarksResultUnconfirmed()
        {
            SetResponse(AccountCredentialOperation.ResetPassword, null);
            using (PasswordResetViewModel model = CreateResetModel())
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.True);
            }
        }

        [TestCase(AccountCredentialClientStatus.EmailVerified)]
        [TestCase(AccountCredentialClientStatus.CodeConfirmed)]
        [TestCase((AccountCredentialClientStatus)int.MaxValue)]
        public void ConfirmCommand_UnexpectedResetReply_BlocksAnotherSave(AccountCredentialClientStatus status)
        {
            SetResponse(AccountCredentialOperation.ResetPassword, new AccountCredentialResult
            {
                Status = status
            });
            using (PasswordResetViewModel model = CreateResetModel())
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.ConfirmCommand.CanExecute(null), Is.False);
            }
        }

        [Test]
        public void ConfirmCommand_ReplyAfterDisposal_DoesNotNotifyProperties()
        {
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            SetPendingRequest(AccountCredentialOperation.ResetPassword, pending.Task);
            using (PasswordResetViewModel model = CreateResetModel())
            {
                model.ConfirmCommand.Execute(null);
                model.Dispose();
                int notificationCount = 0;
                model.PropertyChanged += (_, __) => notificationCount++;

                pending.SetResult(new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.PasswordUpdated
                });

                Assert.That(notificationCount, Is.Zero);
            }
        }

        [Test]
        public void ConfirmCodeCommand_ResetWindowFails_ShowsNewCodeGuidance()
        {
            SetResponse(AccountCredentialOperation.ConfirmRecoveryCode, new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.CodeConfirmed,
                PasswordResetAuthorizationToken = AuthorizationToken
            });
            _dialogs.IsSignInRequiredAfterReset(AuthorizationToken)
                .Returns(callInfo => throw new AccountCredentialDialogException());
            using (var model = new RecoverPasswordViewModel(CreateServices(),
                new AccountEmailChallengeContext(CreateChallenge(), Email, false)))
            {
                model.VerificationCode = "123456";

                model.ConfirmCodeCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_Error_RecoveryResetViewUnavailable"));
            }
        }

        [Test]
        public void Dispose_ResetRequestPending_CancelsTransport()
        {
            CancellationToken transportToken = CancellationToken.None;
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            _client.ExecuteAsync(AccountCredentialOperation.ResetPassword,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(callInfo =>
                {
                    transportToken = callInfo.ArgAt<CancellationToken>(2);
                    transportToken.Register(() => pending.TrySetCanceled());
                    return pending.Task;
                });
            using (PasswordResetViewModel model = CreateResetModel())
            {
                model.ConfirmCommand.Execute(null);

                model.Dispose();

                Assert.That(transportToken.IsCancellationRequested, Is.True);
            }
        }

        private AccountCredentialUiContext CreateServices()
        {
            return new AccountCredentialUiContext
            {
                Client = _client,
                Dialogs = _dialogs,
                GetCultureName = () => "es-MX"
            };
        }

        private PasswordResetViewModel CreateResetModel()
        {
            return new PasswordResetViewModel(CreateServices(), AuthorizationToken)
            {
                NewPassword = Password,
                ConfirmPassword = Password
            };
        }

        private void SetResponse(AccountCredentialOperation operation, AccountCredentialResult notice)
        {
            SetPendingRequest(operation, Task.FromResult(notice));
        }

        private void SetPendingRequest(AccountCredentialOperation operation, Task<AccountCredentialResult> response)
        {
            _client.ExecuteAsync(operation, Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(response);
        }

        private static AccountCredentialResult CreateChallenge()
        {
            return new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.ChallengeIssued,
                ChallengeId = Guid.NewGuid(),
                MaskedEmail = "***ot@example.com",
                NextResendAllowedAtUtc = DateTime.UtcNow.AddSeconds(-1)
            };
        }

        private static void RemoveChallengeField(AccountCredentialResult notice, string missingField)
        {
            switch (missingField)
            {
                case "Identifier":
                    notice.ChallengeId = Guid.Empty;
                    break;
                case "MaskedEmail":
                    notice.MaskedEmail = Email;
                    break;
                default:
                    notice.NextResendAllowedAtUtc = null;
                    break;
            }
        }
    }
}
