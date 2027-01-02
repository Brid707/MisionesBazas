namespace Model.Services
{
    /// <summary>Separates confirmed server data from public failures and uncertain write delivery.</summary>
    public sealed class PlayerProfileClientResult
    {
        public PublicPlayerProfileDetails PublicProfile { get; set; }

        public PlayerProfileDetails Profile { get; set; }

        public string SavedBiography { get; set; }

        public PlayerLeaderboardEntry[] LeaderboardEntries { get; set; }

        public byte? SavedCardSkinId { get; set; }

        public EquippedCardSkin[] EquippedCardSkins { get; set; }

        public PlayerProfileFailureReason? FailureReason { get; set; }

        public PlayerProfileTransportErrorKind TransportErrorKind { get; set; }

        public bool IsSaveUnconfirmed { get; set; }

        public bool IsSuccessful => !FailureReason.HasValue;
    }
}
