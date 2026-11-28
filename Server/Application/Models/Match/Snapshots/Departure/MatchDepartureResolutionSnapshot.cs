namespace Application.Models
{
    /// <summary>Exposes public voting progress while a 4-player match resolves a player's departure.</summary>
    public sealed class MatchDepartureResolutionSnapshot
    {
        public bool IsVotingActive { get; set; }

        public int DepartedUserId { get; set; }

        public int RemainingParticipantsCount { get; set; }

        public int[] VotedUserIds { get; set; }

        public int RestartVotesCount { get; set; }

        public int ReturnToLobbyVotesCount { get; set; }
    }
}
