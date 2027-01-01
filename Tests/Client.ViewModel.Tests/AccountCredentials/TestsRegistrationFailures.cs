using System;
using System.Threading;
using System.Threading.Tasks;

using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsRegistrationFailures
    {
        private IAccountCredentialClient _client;
        private IAccountCredentialDialogService _dialogs;
        private INavigationService _navigation;

        [SetUp]
        public void SetUp()
        {
            _client = Substitute.For<IAccountCredentialClient>();
            _dialogs = Substitute.For<IAccountCredentialDialogService>();
            _navigation = Substitute.For<INavigationService>();
        }

        [TestCase(null)]

        [TestCase(AccountCredentialClientStatus.Unavailable)]
        [TestCase(AccountCredentialClientStatus.RegistrationUnconfirmed)]
        public void SubmitCommand_UnconfirmedResponse_ShowsRegistrationGuidance(AccountCredentialClientStatus? status)
        {
            SetResponse(status == null ? null : new AccountCredentialResult
            {
                Status = status.Value
            });
            using (RegisterViewModel model = CreateModel())
            {
                model.SubmitCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_Error_RegistrationUnconfirmed"));
            }
        }

        [TestCase("Challenge")]
        [TestCase("Email")]
        [TestCase("Resend")]
        public void SubmitCommand_ChallengeDataMissing_DoesNotOpenDialog(string missingField)
        {
            AccountCredentialResult notice = CreateChallenge();
            if (missingField == "Challenge")
            {
                notice.ChallengeId = Guid.Empty;
            }
            else if (missingField == "Email")
            {
                notice.MaskedEmail = "pilot@example.com";
            }
            else
            {
                notice.NextResendAllowedAtUtc = null;
            }
            SetResponse(notice);
            int dialogCount = 0;
            _dialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>()).Returns(context =>
            {
                dialogCount++;
                return false;
            });
            using (RegisterViewModel model = CreateModel())
            {
                model.SubmitCommand.Execute(null);

                Assert.That(dialogCount, Is.Zero);
            }
        }

        [Test]
        public void SubmitCommand_VerificationCannotOpen_ShowsPendingAccountGuidance()
        {
            SetResponse(CreateChallenge());
            _dialogs.IsRegistrationVerified(Arg.Any<AccountEmailChallengeContext>())
                .Returns(context => throw new AccountCredentialDialogException());
            using (RegisterViewModel model = CreateModel())
            {
                model.SubmitCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey,
                    Is.EqualTo("Credential_Error_RegistrationVerificationUnavailable"));
            }
        }

        [Test]
        public void SubmitCommand_ResponseIsNull_ResetsLoading()
        {
            SetResponse(null);
            using (RegisterViewModel model = CreateModel())
            {
                model.SubmitCommand.Execute(null);

                Assert.That(model.IsLoading, Is.False);
            }
        }

        [Test]
        public void SubmitCommand_ResponseIsNull_ClearsPassword()
        {
            SetResponse(null);
            using (RegisterViewModel model = CreateModel())
            {
                model.SubmitCommand.Execute(null);

                Assert.That(model.Password, Is.Empty);
            }
        }

        [Test]
        public void Dispose_RegistrationIsPending_CancelsTransport()
        {
            CancellationToken transportToken = CancellationToken.None;
            var pending = new TaskCompletionSource<AccountCredentialResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            _client.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(callInfo =>
            {
                transportToken = callInfo.ArgAt<CancellationToken>(2);
                transportToken.Register(() => pending.TrySetCanceled());
                return pending.Task;
            });
            RegisterViewModel model = CreateModel();
            model.SubmitCommand.Execute(null);

            model.Dispose();

            Assert.That(transportToken.IsCancellationRequested, Is.True);
        }

        [Test]
        public void SubmitCommand_RequestIsPending_DisablesSubmission()
        {
            var pending = new TaskCompletionSource<AccountCredentialResult>();
            _client.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(pending.Task);
            using (RegisterViewModel model = CreateModel())
            {
                model.SubmitCommand.Execute(null);

                Assert.That(model.SubmitCommand.CanExecute(null), Is.False);
                pending.TrySetResult(null);
            }
        }

        [Test]
        public void SubmitCommand_UsernameExceedsSharedLimit_DisablesSubmission()
        {
            using (RegisterViewModel model = CreateModel())
            {
                model.Username = new string('a', AccountUsernameRules.MaximumUsernameLength + 1);

                Assert.That(model.SubmitCommand.CanExecute(null), Is.False);
            }
        }

        private void SetResponse(AccountCredentialResult notice)
        {
            _client.ExecuteAsync(AccountCredentialOperation.RegisterPendingAccount,
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(notice));
        }

        private RegisterViewModel CreateModel()
        {
            var model = new RegisterViewModel(new ViewModelUiContext(_navigation,
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>()), new AccountCredentialUiContext
                {
                    Client = _client,
                    Dialogs = _dialogs,
                    GetCultureName = () => "es-MX"
                });
            model.Email = "pilot@example.com";
            model.Username = "pilot_one";
            model.Password = "ExamplePassword1!";
            model.PasswordConfirm = model.Password;
            return model;
        }

        private static AccountCredentialResult CreateChallenge()
        {
            return new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.ChallengeIssued,
                ChallengeId = Guid.NewGuid(),
                MaskedEmail = "pil***@example.com",
                NextResendAllowedAtUtc = DateTime.UtcNow.AddMinutes(1)
            };
        }
    }
}
