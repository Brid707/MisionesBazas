using Model.AccountCredentialService;

namespace ViewModel.Models
{
    /// <summary>Retains the private email for resends and the opaque server challenge for one dialog.</summary>
    public sealed class AccountEmailChallengeContext
    {
        public AccountEmailChallengeContext(AccountCredentialNotice notice, string email,
            bool isRegistrationVerification)
        {
            Notice = notice;
            Email = email;
            IsRegistrationVerification = isRegistrationVerification;
        }

        public AccountCredentialNotice Notice { get; set; }

        public string Email { get; }

        public bool IsRegistrationVerification { get; }
    }
}
