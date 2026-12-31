namespace Model.Services
{
    /// <summary>Contains the missions, capacity and privacy selected for a lobby room.</summary>
    public sealed class LobbySettings
    {
        public byte TargetMissionCount { get; set; }

        public byte PlayerLimit { get; set; }

        public bool IsPrivate { get; set; }
    }
}
