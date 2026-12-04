using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>
    /// Carries only the authenticated session and current credential proof, never a target account ID.
    /// </summary>
    [DataContract]
    public sealed class AccountDeletionRequest
    {
        [DataMember(Order = 1)]
        public string AccountSessionToken { get; set; }

        [DataMember(Order = 2)]
        public string CurrentPasswordHash { get; set; }
    }
}
