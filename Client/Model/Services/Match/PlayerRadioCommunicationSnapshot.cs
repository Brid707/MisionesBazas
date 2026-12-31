namespace Model.Services
{
    /// <summary>Describes the card that a participant communicated by radio.</summary>
    public sealed class PlayerRadioCommunicationSnapshot
    {
        public int ParticipantUserId { get; set; }

        public int CommunicatedCardId { get; set; }

        public RadioCommunicationMarker Marker { get; set; }

        public bool HasCommunicatedCardBeenPlayed { get; set; }
    }
}
