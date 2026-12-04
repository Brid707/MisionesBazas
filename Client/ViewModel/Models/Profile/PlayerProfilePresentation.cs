using System;

namespace ViewModel.Models
{
    /// <summary>Presentation projection of the authenticated player's profile decoupled from WCF DTOs.</summary>
    public sealed class PlayerProfilePresentation
    {
        public string Username { get; set; }

        public string Email { get; set; }

        public DateTime AccountCreatedAtUtc { get; set; }

        public int? Level { get; set; }

        public long? TotalXp { get; set; }

        public string Biography { get; set; }
    }
}
