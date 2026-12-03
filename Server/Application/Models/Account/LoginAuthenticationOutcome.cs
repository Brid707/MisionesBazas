using System;

namespace Application.Models
{
    public sealed class LoginAuthenticationOutcome
    {
        public LoginAuthenticationStatus Status { get; set; }

        public AuthenticatedUserData User { get; set; }

        public string AccountSessionToken { get; set; }

        public bool IsPermanentBan { get; set; }

        public DateTime? BanEndsAtUtc { get; set; }

        public DateTime EvaluatedAtUtc { get; set; }
    }
}
