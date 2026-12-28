using Model.Services;
using ViewModel.Services;

namespace ViewModel.Models
{
    public sealed class LoginViewModelDependencyContext
    {
        public ViewModelUiContext UiServices { get; set; }

        public IChatModerationPresenter ChatModerationPresenter { get; set; }

        public AccountCredentialUiContext AccountCredentials { get; set; }

        public IAuthenticationClient AuthenticationClient { get; set; }
    }
}
