using Model.Services;
using ViewModel.Services;

namespace ViewModel.Models
{
    public sealed class LoginViewModelDependencies
    {
        public ViewModelUiServices UiServices { get; set; }

        public IChatModerationPresenter ChatModerationPresenter { get; set; }

        public AccountCredentialUiServices AccountCredentials { get; set; }

        public IAuthenticationClient AuthenticationClient { get; set; }
    }
}
