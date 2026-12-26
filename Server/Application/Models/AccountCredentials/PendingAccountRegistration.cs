using System;

namespace Application.Models
{
    /// <summary>Contains PendingAccountRegistration data without transport or persistence dependencies.</summary>
    public sealed class PendingAccountRegistration
    {
        public string Username { get; set; }

        public string Email { get; set; }

        public string PasswordHash { get; set; }
    }
}
