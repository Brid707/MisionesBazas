using System;
using System.Threading;
using System.Threading.Tasks;

using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsEmailVerificationFailures
    {
        private const string VerificationCode = "123456";
        private const string Email = "pilot@example.com";
        private const string MaskedEmail = "***ot@example.com";
        private const string UnavailableKey = "Credential_Error_Unavailable";
        private const string UnconfirmedKey = "Credential_Error_EmailVerificationUnconfirmed";
        private IAccountCredentialClient _client;
        private AccountEmailChallengeContext _context;
        private SynchronizationContext _previousContext;

        [SetUp]
        public void SetUp()
        {
            _previousContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            _client = Substitute.For<IAccountCredentialClient>();
            _context = new AccountEmailChallengeContext(CreateChallenge(), Email, true);
        }

        [TearDown]
        public void TearDown()
        {
            SynchronizationContext.SetSynchronizationContext(_previousContext);
        }

        [TestCase(true, UnconfirmedKey)]
        [TestCase(false, UnavailableKey)]
        public void ExecuteCommand_NullResponse_ShowsSafeFeedback(bool isConfirmation, string expectedKey)
        {
            SetResponse(ResolveOperation(isConfirmation), Task.FromResult<AccountCredentialResult>(null));
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, isConfirmation);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo(expectedKey));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExecuteCommand_UnsupportedStatus_ShowsUnavailable(bool isConfirmation)
        {
            SetResponse(ResolveOperation(isConfirmation), Task.FromResult(new AccountCredentialResult
            {
                Status = (AccountCredentialClientStatus)int.MaxValue
            }));
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, isConfirmation);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo(UnavailableKey));
            }
        }

        [TestCase("Identifier")]
        [TestCase("Email")]
        [TestCase("Cooldown")]
        public void ResendCodeCommand_IncompleteChallenge_PreservesPreviousChallenge(string missingField)
        {
            AccountCredentialResult previous = _context.Notice;
            AccountCredentialResult response = CreateChallenge();
            RemoveChallengeField(response, missingField);
            SetResponse(AccountCredentialOperation.ResendRegistrationCode, Task.FromResult(response));
            using (EmailVerificationViewModel model = CreateModel())
            {
                model.ResendCodeCommand.Execute(null);

                Assert.That(_context.Notice, Is.SameAs(previous));
            }
        }

        [TestCase("Identifier")]
        [TestCase("Email")]
        [TestCase("Cooldown")]
        public void ResendCodeCommand_IncompleteChallenge_ShowsUnavailable(string missingField)
        {
            AccountCredentialResult response = CreateChallenge();
            RemoveChallengeField(response, missingField);
            SetResponse(AccountCredentialOperation.ResendRegistrationCode, Task.FromResult(response));
            using (EmailVerificationViewModel model = CreateModel())
            {
                model.ResendCodeCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo(UnavailableKey));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Dispose_RequestPending_CancelsTransport(bool isConfirmation)
        {
            CancellationToken transportToken = CancellationToken.None;
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            AccountCredentialOperation operation = ResolveOperation(isConfirmation);
            SetResponse(operation, pending.Task);
            _client.ExecuteAsync(operation, Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(callInfo =>
                {
                    transportToken = callInfo.ArgAt<CancellationToken>(2);
                    transportToken.Register(() => pending.TrySetCanceled());
                    return pending.Task;
                });
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, isConfirmation);

                model.Dispose();

                Assert.That(transportToken.IsCancellationRequested, Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExecuteCommand_ResponseAfterDisposal_DoesNotNotifyProperties(bool isConfirmation)
        {
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            SetResponse(ResolveOperation(isConfirmation), pending.Task);
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, isConfirmation);
                model.Dispose();
                int notificationCount = 0;
                model.PropertyChanged += (_, __) => notificationCount++;

                pending.SetResult(CreateChallenge());

                Assert.That(notificationCount, Is.Zero);
            }
        }

        [Test]
        public void ConfirmCodeCommand_RecoverySuccessInRegistration_DoesNotOpenPasswordReset()
        {
            SetResponse(AccountCredentialOperation.ConfirmRegistrationEmail, Task.FromResult(
                new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.CodeConfirmed,
                    PasswordResetAuthorizationToken = "fixture-reset-token"
                }));
            using (EmailVerificationViewModel model = CreateModel())
            {
                bool hasAuthorizedRecovery = false;
                model.RecoveryAuthorized += (_, __) => hasAuthorizedRecovery = true;

                ExecuteCommand(model, true);

                Assert.That(hasAuthorizedRecovery, Is.False);
            }
        }

        [Test]
        public void ResendCodeCommand_CompleteChallenge_UpdatesCooldown()
        {
            AccountCredentialResult response = CreateChallenge();
            response.NextResendAllowedAtUtc = DateTime.UtcNow.AddSeconds(
                AccountCredentialRules.ResendCooldownSeconds);
            SetResponse(AccountCredentialOperation.ResendRegistrationCode, Task.FromResult(response));
            using (EmailVerificationViewModel model = CreateModel())
            {
                model.ResendCodeCommand.Execute(null);

                Assert.That(model.ResendCodeCommand.CanExecute(null), Is.False);
            }
        }

        [Test]
        public void ConfirmCodeCommand_EmailVerified_ClosesDialog()
        {
            SetResponse(AccountCredentialOperation.ConfirmRegistrationEmail, Task.FromResult(
                new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.EmailVerified
                }));
            using (EmailVerificationViewModel model = CreateModel())
            {
                bool hasRequestedClose = false;
                model.CloseRequested += (_, __) => hasRequestedClose = true;

                ExecuteCommand(model, true);

                Assert.That(hasRequestedClose, Is.True);
            }
        }

        [Test]
        public void ConfirmCodeCommand_VerificationUnconfirmed_DisablesRepeatedConfirmation()
        {
            SetResponse(AccountCredentialOperation.ConfirmRegistrationEmail, Task.FromResult(
                new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.EmailVerificationUnconfirmed
                }));
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, true);

                Assert.That(model.ConfirmCodeCommand.CanExecute(null), Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExecuteCommand_RequestPending_DisablesOtherOperation(bool isConfirmation)
        {
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            SetResponse(ResolveOperation(isConfirmation), pending.Task);
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, isConfirmation);

                bool canExecuteOther = isConfirmation
                    ? model.ResendCodeCommand.CanExecute(null)
                    : model.ConfirmCodeCommand.CanExecute(null);

                Assert.That(canExecuteOther, Is.False);
            }
        }

        [Test]
        public void CloseCommand_RequestPending_CancelsTransport()
        {
            CancellationToken transportToken = CancellationToken.None;
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            _client.ExecuteAsync(AccountCredentialOperation.ConfirmRegistrationEmail,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(callInfo =>
                {
                    transportToken = callInfo.ArgAt<CancellationToken>(2);
                    transportToken.Register(() => pending.TrySetCanceled());
                    return pending.Task;
                });
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, true);

                model.CloseCommand.Execute(null);

                Assert.That(transportToken.IsCancellationRequested, Is.True);
            }
        }

        [Test]
        public void ConfirmCodeCommand_VerifiedResponseAfterDisposal_DoesNotVerifyEmail()
        {
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            SetResponse(AccountCredentialOperation.ConfirmRegistrationEmail, pending.Task);
            using (EmailVerificationViewModel model = CreateModel())
            {
                ExecuteCommand(model, true);
                model.Dispose();

                pending.SetResult(new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.EmailVerified
                });

                Assert.That(model.HasEmailBeenVerified, Is.False);
            }
        }

        private EmailVerificationViewModel CreateModel()
        {
            return new EmailVerificationViewModel(new AccountCredentialUiContext
            {
                Client = _client,
                GetCultureName = () => "es-MX"
            }, _context);
        }

        private void SetResponse(AccountCredentialOperation operation, Task<AccountCredentialResult> response)
        {
            _client.ExecuteAsync(operation, Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(response);
        }

        private static AccountCredentialOperation ResolveOperation(bool isConfirmation)
        {
            return isConfirmation
                ? AccountCredentialOperation.ConfirmRegistrationEmail
                : AccountCredentialOperation.ResendRegistrationCode;
        }

        private static void ExecuteCommand(EmailChallengeViewModel model, bool isConfirmation)
        {
            model.VerificationCode = VerificationCode;
            if (isConfirmation)
            {
                model.ConfirmCodeCommand.Execute(null);
            }
            else
            {
                model.ResendCodeCommand.Execute(null);
            }
        }

        private static AccountCredentialResult CreateChallenge()
        {
            return new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.ChallengeIssued,
                ChallengeId = Guid.NewGuid(),
                MaskedEmail = MaskedEmail,
                NextResendAllowedAtUtc = DateTime.UtcNow.AddSeconds(-1)
            };
        }

        private static void RemoveChallengeField(AccountCredentialResult response, string missingField)
        {
            switch (missingField)
            {
                case "Identifier":
                    response.ChallengeId = Guid.Empty;
                    break;
                case "Email":
                    response.MaskedEmail = Email;
                    break;
                default:
                    response.NextResendAllowedAtUtc = null;
                    break;
            }
        }
    }
}
