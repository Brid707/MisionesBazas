using System;
using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Defines explicit bounded account-credential communication data.</summary>
    [DataContract]
    public sealed class AccountCredentialNotice
    {
        [DataMember(Order = 1)]
        public AccountCredentialStatus Status { get; set; }

        [DataMember(Order = 2)]
        public Guid ChallengeId { get; set; }

        [DataMember(Order = 3)]
        public string MaskedEmail { get; set; }

        [DataMember(Order = 4)]
        public string PasswordResetAuthorizationToken { get; set; }

        [DataMember(Order = 5)]
        public DateTime? NextResendAllowedAtUtc { get; set; }
    }
}
