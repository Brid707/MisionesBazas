using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Confirms registration email ownership without granting a password-reset permission.</summary>
    public sealed class EmailVerificationViewModel : EmailChallengeViewModel
    {
        public EmailVerificationViewModel(AccountCredentialUiServices services,
            AccountEmailChallengeContext context) : base(services, context)
        {
        }
    }
}
