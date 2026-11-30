using System.Linq;
using System.Reflection;
using System.ServiceModel;
using System;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsCredentialClientFailures
    {
        [TestCase("ConnectionFailed")]
        [TestCase("ConnectionTimeout")]
        [TestCase("ClientConfigurationInvalid")]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void LoginFailure_ShowsLocalizedFeedbackAndAllowsManualRetry(string status)
        {
            var uiServices = new global::ViewModel.Services.ViewModelUiServices(
                Substitute.For<global::ViewModel.Services.INavigationService>(),
                Substitute.For<global::ViewModel.Services.IDialogService>(), Substitute.For<ILoggerService>());
            using (var model = new global::ViewModel.ViewModels.LoginViewModel(uiServices,
                Substitute.For<global::ViewModel.Services.IChatModerationPresenter>(),
                new global::ViewModel.Services.AccountCredentialUiServices()))
            {
                MethodInfo handle = typeof(global::ViewModel.ViewModels.LoginViewModel).GetMethod("HandleLoginFailure",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                handle.Invoke(model, new object[] { status, "FixtureCategory", "ChannelOpening" });
                Assert.That(model.EmailVerificationFeedbackKey, Is.EqualTo("Credential_" + status));
                Assert.That(model.IsLoading, Is.False);
                Assert.That(model.LoginCommand.CanExecute(null), Is.True);
            }
        }
    }
}
