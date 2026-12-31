namespace Model.Services
{
    /// <summary>Describes the vote that follows the departure of a participant.</summary>
    public sealed class MatchDepartureResolutionSnapshot
    {
        public bool IsVotingActive { get; set; }

        public int DepartedUserId { get; set; }

        public int RemainingParticipantsCount { get; set; }

        public int[] VotedUserIds { get; set; }
    }
}
