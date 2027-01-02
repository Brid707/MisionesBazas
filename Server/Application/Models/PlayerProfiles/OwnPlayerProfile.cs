using System;
using Domain;

namespace Application.Models
{
    /// <summary>Contains persisted account data without persistence entities or WCF attributes.</summary>
    public sealed class OwnPlayerProfile
    {
        public string Username { get; set; }

        public string Email { get; set; }

        public DateTime AccountCreatedAtUtc { get; set; }

        public string Biography { get; set; }

        public long? TotalXp { get; set; }

        public int? Level { get; set; }

        public CardSkin EquippedCardSkin { get; set; }
    }
}
