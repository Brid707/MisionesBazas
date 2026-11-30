using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Changes credentials only from the registered account session, with the current password.</summary>
    public sealed class ChangePasswordViewModel : AccountPasswordEntryViewModel
    {
        public ChangePasswordViewModel(AccountCredentialUiServices services) : base(services, true, null)
        {
        }
    }
}
