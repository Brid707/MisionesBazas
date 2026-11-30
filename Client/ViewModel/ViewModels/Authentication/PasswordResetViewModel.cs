using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Resets credentials only with the one-use authorization obtained after a valid recovery code.</summary>
    public sealed class PasswordResetViewModel : AccountPasswordEntryViewModel
    {
        public PasswordResetViewModel(AccountCredentialUiServices services, string authorizationToken) : base(
            services, false, authorizationToken)
        {
        }
    }
}
