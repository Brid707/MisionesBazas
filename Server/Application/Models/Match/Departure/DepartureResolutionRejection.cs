namespace Application.Models
{
    /// <summary>Identifies why a post-departure vote submission was rejected.</summary>
    public enum DepartureResolutionRejection
    {
        None = 0,
        InvalidSubmission = 1,
        MatchUnavailable = 2,
        ParticipantNotAllowed = 3,
        WrongMissionAttempt = 4,
        VotingNotActive = 5,
        AlreadyVoted = 6,
        StaleMatchState = 7
    }
}
