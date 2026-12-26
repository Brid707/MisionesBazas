using System;

namespace Application.Models
{
    /// <summary>Contains only the identity and expiration of a server-memory reset permission.</summary>
    public sealed class AccountPasswordResetAuthorizationState
    {
        public int AccountUserId { get; set; }

        public DateTime ExpiresAtUtc { get; set; }
    }
}
