using System.Runtime.Serialization;
using System;

namespace Services.DataContracts
{
    /// <summary>Defines explicit bounded account-credential communication data.</summary>
    [DataContract]
    public sealed class AccountCredentialSubmission
    {
        [DataMember(Order = 1)]
        public string Email { get; set; }

        [DataMember(Order = 2)]
        public string Username { get; set; }

        [DataMember(Order = 3)]
        public string CurrentPassword { get; set; }

        [DataMember(Order = 4)]
        public string NewPassword { get; set; }

        [DataMember(Order = 5)]
        public string EmailCultureName { get; set; }

        [DataMember(Order = 6)]
        public Guid ChallengeId { get; set; }

        [DataMember(Order = 7)]
        public string VerificationCode { get; set; }

        [DataMember(Order = 8)]
        public string PasswordResetAuthorizationToken { get; set; }

        [DataMember(Order = 9)]
        public string AccountSessionToken { get; set; }
    }
}
