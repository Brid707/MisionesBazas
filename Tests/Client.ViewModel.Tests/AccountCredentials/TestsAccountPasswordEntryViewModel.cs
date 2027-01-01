using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsAccountPasswordEntryViewModel
    {
        private const string PasswordUpdatedKey = "Credential_Message_PasswordUpdated";
        private const string NotAllowedKey = "Credential_Error_ChangePasswordNotAllowed";
        private const string UnavailableKey = "Credential_Error_Unavailable";
        private const string ConnectionFailedKey = "Credential_Error_ConnectionFailed";
        private const string ConnectionTimeoutKey = "Credential_Error_ConnectionTimeout";
        private const string ClientConfigurationInvalidKey = "Credential_Error_ClientConfigurationInvalid";
        private const string PreviousPassword = "PreviousPass1!";
        private const string ValidNewPassword = "ValidPass1!";
        private const string ReplacementPassword = "AnotherPass1!";
        private const string ResetPermissionToken = "opaque-permission";
        private const int ExpectedSubmissionCount = 1;

        [TestCase(AccountCredentialClientStatus.PasswordUpdated, true)]
        [TestCase(AccountCredentialClientStatus.NotAllowed, false)]
        [TestCase(AccountCredentialClientStatus.Unavailable, false)]
        [TestCase(AccountCredentialClientStatus.ConnectionFailed, false)]
        [TestCase(AccountCredentialClientStatus.ConnectionTimeout, false)]
        [TestCase(AccountCredentialClientStatus.ClientConfigurationInvalid, false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_UpdatesPasswordState(AccountCredentialClientStatus status,
            bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.HasPasswordBeenUpdated, Is.EqualTo(hasSucceeded));
            }
        }

        [TestCase(AccountCredentialClientStatus.PasswordUpdated, true)]
        [TestCase(AccountCredentialClientStatus.NotAllowed, false)]
        [TestCase(AccountCredentialClientStatus.Unavailable, false)]
        [TestCase(AccountCredentialClientStatus.ConnectionFailed, false)]
        [TestCase(AccountCredentialClientStatus.ConnectionTimeout, false)]
        [TestCase(AccountCredentialClientStatus.ClientConfigurationInvalid, false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_UpdatesSignInRequirement(AccountCredentialClientStatus status,
            bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsSignInRequired, Is.EqualTo(hasSucceeded));
            }
        }

        [TestCase(AccountCredentialClientStatus.PasswordUpdated)]
        [TestCase(AccountCredentialClientStatus.NotAllowed)]
        [TestCase(AccountCredentialClientStatus.Unavailable)]
        [TestCase(AccountCredentialClientStatus.ConnectionFailed)]
        [TestCase(AccountCredentialClientStatus.ConnectionTimeout)]
        [TestCase(AccountCredentialClientStatus.ClientConfigurationInvalid)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_IsNotUnconfirmed(AccountCredentialClientStatus status)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.False);
            }
        }

        [TestCase(AccountCredentialClientStatus.PasswordUpdated, PasswordUpdatedKey)]
        [TestCase(AccountCredentialClientStatus.NotAllowed, NotAllowedKey)]
        [TestCase(AccountCredentialClientStatus.Unavailable, UnavailableKey)]
        [TestCase(AccountCredentialClientStatus.ConnectionFailed, ConnectionFailedKey)]
        [TestCase(AccountCredentialClientStatus.ConnectionTimeout, ConnectionTimeoutKey)]
        [TestCase(AccountCredentialClientStatus.ClientConfigurationInvalid, ClientConfigurationInvalidKey)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_ShowsFeedback(AccountCredentialClientStatus status,
            string expectedFeedbackKey)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo(expectedFeedbackKey));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_FlagsUnconfirmedUpdate(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_DoesNotConfirmUpdate(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.HasPasswordBeenUpdated, Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_RequiresSignIn(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsSignInRequired, Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsCurrentPassword(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.CurrentPassword, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsNewPassword(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.NewPassword, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsConfirmPassword(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.ConfirmPassword, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_BlocksResubmission(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);
                model.NewPassword = ReplacementPassword;
                model.ConfirmPassword = model.NewPassword;

                bool canExecuteAfterUpdate = model.ConfirmCommand.CanExecute(null);

                Assert.That(canExecuteAfterUpdate, Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_DoesNotResend(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.PasswordUpdateUnconfirmed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);
                model.NewPassword = ReplacementPassword;
                model.ConfirmPassword = model.NewPassword;

                model.ConfirmCommand.Execute(null);

                Assert.That(client.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                    == nameof(IAccountCredentialClient.ExecuteAsync)), Is.EqualTo(ExpectedSubmissionCount));
            }
        }

        [TestCase(true, "Credential_Error_ChangePasswordNotAllowed")]
        [TestCase(false, "Credential_Error_NotAllowed")]
        public void ConfirmCommand_NotAllowed_UsesPurposeSpecificFeedback(bool isCurrentPasswordRequired,
            string expectedResourceKey)
        {
            IAccountCredentialClient client = CreateClient(AccountCredentialClientStatus.NotAllowed);
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo(expectedResourceKey));
            }
        }

        private static IAccountCredentialClient CreateClient(AccountCredentialClientStatus status)
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(Arg.Any<AccountCredentialOperation>(),
                Arg.Any<AccountCredentialSubmission>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new AccountCredentialResult
            {
                Status = status
            }));
            return client;
        }

        private static AccountPasswordEntryViewModel CreateModel(IAccountCredentialClient client,
            bool isCurrentPasswordRequired)
        {
            var services = new AccountCredentialUiContext
            {
                Client = client
            };
            AccountPasswordEntryViewModel model = isCurrentPasswordRequired
                ? (AccountPasswordEntryViewModel)new ChangePasswordViewModel(services)
                : new PasswordResetViewModel(services, ResetPermissionToken);
            model.CurrentPassword = PreviousPassword;
            model.NewPassword = ValidNewPassword;
            model.ConfirmPassword = model.NewPassword;
            return model;
        }
    }
}
