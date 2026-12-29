using Model.Services;

namespace ViewModel.Models
{
    /// <summary>Retains the private email for resends and the opaque server challenge for one dialog.</summary>
    public sealed class AccountEmailChallengeContext
    {
        public AccountEmailChallengeContext(AccountCredentialResult notice, string email,
            bool isRegistrationVerification)
        {
            Notice = notice;
            Email = email;
            IsRegistrationVerification = isRegistrationVerification;
        }

        public AccountCredentialResult Notice { get; set; }

        public string Email { get; }

        public bool IsRegistrationVerification { get; }
    }
}
