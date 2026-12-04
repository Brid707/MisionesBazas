using System.Linq;
using System.Threading.Tasks;
using Model.AccountCredentialService;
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
        [TestCase("PasswordUpdated", true)]
        [TestCase("NotAllowed", false)]
        [TestCase("Unavailable", false)]
        [TestCase("ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_ReportsPasswordUpdatedState(string status, bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.HasPasswordBeenUpdated, Is.EqualTo(hasSucceeded));
            }
        }

        [TestCase("PasswordUpdated", true)]
        [TestCase("NotAllowed", false)]
        [TestCase("Unavailable", false)]
        [TestCase("ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_ReportsSignInRequirement(string status, bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsSignInRequired, Is.EqualTo(hasSucceeded));
            }
        }

        [TestCase("PasswordUpdated", true)]
        [TestCase("NotAllowed", false)]
        [TestCase("Unavailable", false)]
        [TestCase("ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_DoesNotReportUnconfirmedSave(string status, bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.False);
            }
        }

        [TestCase("PasswordUpdated", true)]
        [TestCase("NotAllowed", false)]
        [TestCase("Unavailable", false)]
        [TestCase("ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_SelectsOutcomeFeedback(string status, bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_" + status));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ReportsUnconfirmedSave(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_DoesNotReportSuccessfulUpdate(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.HasPasswordBeenUpdated, Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_RequiresSignIn(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.IsSignInRequired, Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsCurrentPassword(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.CurrentPassword, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsNewPassword(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.NewPassword, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsPasswordConfirmation(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {

                model.ConfirmCommand.Execute(null);

                Assert.That(model.ConfirmPassword, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_BlocksResubmission(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);
                model.NewPassword = "AnotherPass1!";

                model.ConfirmPassword = model.NewPassword;

                Assert.That(model.ConfirmCommand.CanExecute(null), Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_DoesNotResendPassword(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);
                model.NewPassword = "AnotherPass1!";
                model.ConfirmPassword = model.NewPassword;

                model.ConfirmCommand.Execute(null);

                Assert.That(client.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                    == nameof(IAccountCredentialClient.ExecuteAsync)), Is.EqualTo(1));
            }
        }

        private static IAccountCredentialClient CreateClient(string status)
        {
            IAccountCredentialClient client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(Arg.Any<AccountCredentialOperation>(),
                Arg.Any<AccountCredentialSubmission>()).Returns(Task.FromResult(new AccountCredentialNotice
            {
                Status = status
            }));
            return client;
        }

        private static AccountPasswordEntryViewModel CreateModel(IAccountCredentialClient client,
            bool isCurrentPasswordRequired)
        {
            var services = new AccountCredentialUiServices

            {
                Client = client
            };
            AccountPasswordEntryViewModel model = isCurrentPasswordRequired
            ? (AccountPasswordEntryViewModel)new ChangePasswordViewModel(
                services) : new PasswordResetViewModel(services, "opaque-permission");
            model.CurrentPassword = "PreviousPass1!";
            model.NewPassword = "ValidPass1!";
            model.ConfirmPassword = model.NewPassword;
            return model;
        }
    }
}
