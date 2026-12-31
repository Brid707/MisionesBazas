namespace Model.Services
{
    /// <summary>Describes the answer of a participant about the hidden objectives.</summary>
    public sealed class BlindObjectiveParticipantSnapshot
    {
        public int ParticipantUserId { get; set; }

        public BlindObjectiveResponse Response { get; set; }
    }
}
