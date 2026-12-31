using System;

namespace Model.Services
{
    /// <summary>Describes the profile that other players are allowed to see.</summary>
    public sealed class PublicPlayerProfileDetails
    {
        public int ProfileOwnerUserId { get; set; }

        public string Username { get; set; }

        public string Biography { get; set; }

        public DateTime AccountCreatedAtUtc { get; set; }

        public long? TotalXp { get; set; }

        public int? Level { get; set; }
    }
}
