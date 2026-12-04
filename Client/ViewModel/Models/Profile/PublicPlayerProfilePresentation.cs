using System;

namespace ViewModel.Models
{
    /// <summary>Presentation projection of public player profile data decoupled from WCF DTOs.</summary>
    public sealed class PublicPlayerProfilePresentation
    {
        public int ProfileOwnerUserId { get; set; }

        public string Username { get; set; }

        public DateTime AccountCreatedAtUtc { get; set; }

        public int? Level { get; set; }

        public long? TotalXp { get; set; }

        public string Biography { get; set; }
    }
}
