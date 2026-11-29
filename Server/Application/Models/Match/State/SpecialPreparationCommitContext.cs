namespace Application.Models
{
    /// <summary>
    /// Groups the inputs required to commit a validated special preparation action.
    /// </summary>
    public sealed class SpecialPreparationCommitContext
    {
        public MissionPreparationRequest Request { get; set; }

        public int ParticipantUserId { get; set; }

        public SpecialPreparationChange PreparedChange { get; set; }

        public long CommittedVersion { get; set; }
    }
}
