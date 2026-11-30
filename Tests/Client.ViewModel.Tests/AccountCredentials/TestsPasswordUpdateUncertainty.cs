using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsPasswordUpdateUncertainty
    {
        [TestCase("PasswordUpdated", true)]
        [TestCase("NotAllowed", false)]
        [TestCase("Unavailable", false)]
        [TestCase("ConnectionFailed", false)]
        [TestCase("ConnectionTimeout", false)]
        [TestCase("ClientConfigurationInvalid", false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void PasswordDialog_DefiniteOutcome_DoesNotReportUncertainty(string status, bool succeeded)
        {
            var client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(Arg.Any<AccountCredentialOperation>(), Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(new AccountCredentialNotice { Status = status }));
            using (var model = new ChangePasswordViewModel(new AccountCredentialUiServices { Client = client }))
            {
                model.CurrentPassword = "PreviousPass1!";
                model.NewPassword = "ValidPass1!";
                model.ConfirmPassword = model.NewPassword;
                model.ConfirmCommand.Execute(null);
                Assert.That(model.WasPasswordUpdated, Is.EqualTo(succeeded));
                Assert.That(model.RequiresSignIn, Is.EqualTo(succeeded));
                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.False);
                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Credential_" + status));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void PasswordDialog_Unconfirmed_ClearsInputsAndBlocksResubmission(bool requiresCurrentPassword)
        {
            var client = Substitute.For<IAccountCredentialClient>();
            client.ExecuteAsync(Arg.Any<AccountCredentialOperation>(), Arg.Any<AccountCredentialSubmission>())
                .Returns(Task.FromResult(new AccountCredentialNotice { Status = "PasswordUpdateUnconfirmed" }));
            var services = new AccountCredentialUiServices { Client = client };
            using (AccountPasswordEntryViewModel model = requiresCurrentPassword
                ? (AccountPasswordEntryViewModel)new ChangePasswordViewModel(services)
                : new PasswordResetViewModel(services, "opaque-permission"))
            {
                model.CurrentPassword = "PreviousPass1!";
                model.NewPassword = "ValidPass1!";
                model.ConfirmPassword = model.NewPassword;
                model.ConfirmCommand.Execute(null);
                Assert.That(model.IsPasswordUpdateUnconfirmed, Is.True);
                Assert.That(model.WasPasswordUpdated, Is.False);
                Assert.That(model.RequiresSignIn, Is.True);
                Assert.That(model.CurrentPassword, Is.Empty);
                Assert.That(model.NewPassword, Is.Empty);
                Assert.That(model.ConfirmPassword, Is.Empty);
                model.NewPassword = "AnotherPass1!";
                model.ConfirmPassword = model.NewPassword;
                Assert.That(model.ConfirmCommand.CanExecute(null), Is.False);
                model.ConfirmCommand.Execute(null);
                client.Received(1).ExecuteAsync(Arg.Any<AccountCredentialOperation>(),
                    Arg.Any<AccountCredentialSubmission>());
            }
        }
    }
}
