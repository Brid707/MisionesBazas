namespace Model.Services
{
    /// <summary>Describes the progress of the distress signal of a mission attempt.</summary>
    public sealed class DistressSignalSnapshot
    {
        public bool HasUsedDistressSignal { get; set; }

        public bool IsInProgress { get; set; }

        public DistressPassDirection AgreedDirection { get; set; }

        public int[] SubmittedParticipantUserIds { get; set; }

        public int InitiatorUserId { get; set; }

        public bool HasBeenRejected { get; set; }

        public DistressSignalPhase CurrentStep { get; set; }

        public int[] VotedYesUserIds { get; set; }

        public int[] DirectionVotedUserIds { get; set; }
    }
}
