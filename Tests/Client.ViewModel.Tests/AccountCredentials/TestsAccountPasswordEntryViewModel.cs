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
        [TestCase("PasswordUpdated", "Credential_Message_PasswordUpdated", true)]
        [TestCase("NotAllowed", "Credential_Error_NotAllowed", false)]
        [TestCase("Unavailable", "Credential_Error_Unavailable", false)]
        [TestCase("ConnectionFailed", "Credential_Error_ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", "Credential_Error_ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", "Credential_Error_ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_DefiniteOutcome_UpdatesStateAndFeedback(
            string status, string expectedFeedbackKey, bool hasSucceeded)
        {
            IAccountCredentialClient client = CreateClient(status);
            using (AccountPasswordEntryViewModel model = CreateModel(client, true))
            {
                model.ConfirmCommand.Execute(null);

                Assert.Multiple(() =>
                {
                    Assert.That(model.HasPasswordBeenUpdated, Is.EqualTo(hasSucceeded));
                    Assert.That(model.IsSignInRequired, Is.EqualTo(hasSucceeded));
                    Assert.That(model.IsPasswordUpdateUnconfirmed, Is.False);
                    Assert.That(model.FeedbackResourceKey, Is.EqualTo(expectedFeedbackKey));
                });
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_ClearsPasswordsAndRequiresSignIn(bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);

                Assert.Multiple(() =>
                {
                    Assert.That(model.IsPasswordUpdateUnconfirmed, Is.True);
                    Assert.That(model.HasPasswordBeenUpdated, Is.False);
                    Assert.That(model.IsSignInRequired, Is.True);
                    Assert.That(model.CurrentPassword, Is.Empty);
                    Assert.That(model.NewPassword, Is.Empty);
                    Assert.That(model.ConfirmPassword, Is.Empty);
                });
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void ConfirmCommand_UnconfirmedResult_BlocksResubmissionAndDoesNotResend(
            bool isCurrentPasswordRequired)
        {
            IAccountCredentialClient client = CreateClient("PasswordUpdateUnconfirmed");
            using (AccountPasswordEntryViewModel model = CreateModel(client, isCurrentPasswordRequired))
            {
                model.ConfirmCommand.Execute(null);
                model.NewPassword = "AnotherPass1!";
                model.ConfirmPassword = model.NewPassword;

                bool canExecuteAfterUpdate = model.ConfirmCommand.CanExecute(null);
                model.ConfirmCommand.Execute(null);

                Assert.Multiple(() =>
                {
                    Assert.That(canExecuteAfterUpdate, Is.False);
                    Assert.That(client.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                        == nameof(IAccountCredentialClient.ExecuteAsync)), Is.EqualTo(1));
                });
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
            var services = new AccountCredentialUiContext
            {
                Client = client
            };
            AccountPasswordEntryViewModel model = isCurrentPasswordRequired
                ? (AccountPasswordEntryViewModel)new ChangePasswordViewModel(services)
                : new PasswordResetViewModel(services, "opaque-permission");
            model.CurrentPassword = "PreviousPass1!";
            model.NewPassword = "ValidPass1!";
            model.ConfirmPassword = model.NewPassword;
            return model;
        }
    }
}
