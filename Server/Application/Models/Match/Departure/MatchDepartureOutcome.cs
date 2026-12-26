using System;

namespace Application.Models
{
    /// <summary>Represents the authoritative result of a participant exiting an active match.</summary>
    public sealed class MatchDepartureOutcome
    {
        private const int InvalidUserId = 0;
        private const long MinimumValidVersion = 0;

        private MatchDepartureOutcome(int departedUserId, long committedMatchStateVersion)
        {
            IsProcessed = false;
            ResolutionStatus = MatchDepartureResolutionStatus.None;
            DepartedUserId = departedUserId;
            CommittedMatchStateVersion = committedMatchStateVersion;
            ShouldRemoveMatch = false;
        }

        private MatchDepartureOutcome(MatchDepartureResolutionStatus resolutionStatus, int departedUserId,
            long committedMatchStateVersion)
        {
            IsProcessed = true;
            ResolutionStatus = resolutionStatus;
            DepartedUserId = departedUserId;
            CommittedMatchStateVersion = committedMatchStateVersion;
            ShouldRemoveMatch = resolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby;
        }

        private MatchDepartureOutcome(int departedUserId, long committedMatchStateVersion, bool shouldRemoveMatch)
        {
            IsProcessed = true;
            ResolutionStatus = MatchDepartureResolutionStatus.TerminatedMatchExit;
            DepartedUserId = departedUserId;
            CommittedMatchStateVersion = committedMatchStateVersion;
            ShouldRemoveMatch = shouldRemoveMatch;
        }

        public bool IsProcessed { get; }

        public MatchDepartureResolutionStatus ResolutionStatus { get; }

        public int DepartedUserId { get; }

        public long CommittedMatchStateVersion { get; }

        public bool ShouldRemoveMatch { get; }

        public static MatchDepartureOutcome CreateNotProcessed(int departedUserId,
            long committedMatchStateVersion = MinimumValidVersion)
        {
            if (committedMatchStateVersion < MinimumValidVersion)
            {
                throw new ArgumentOutOfRangeException(nameof(committedMatchStateVersion));
            }

            return new MatchDepartureOutcome(departedUserId, committedMatchStateVersion);
        }

        public static MatchDepartureOutcome CreateReturnedToLobby(int departedUserId, long committedMatchStateVersion)
        {
            ValidateProcessedArguments(departedUserId, committedMatchStateVersion);

            return new MatchDepartureOutcome(MatchDepartureResolutionStatus.ReturnedToLobby, departedUserId,
                committedMatchStateVersion);
        }

        public static MatchDepartureOutcome CreateVotingResolution(int departedUserId, long committedMatchStateVersion)
        {
            ValidateProcessedArguments(departedUserId, committedMatchStateVersion);

            return new MatchDepartureOutcome(MatchDepartureResolutionStatus.VotingResolution, departedUserId,
                committedMatchStateVersion);
        }

        public static MatchDepartureOutcome CreateTerminatedExit(int departedUserId, long committedMatchStateVersion,
            bool shouldRemoveMatch)
        {
            ValidateProcessedArguments(departedUserId, committedMatchStateVersion);

            return new MatchDepartureOutcome(departedUserId, committedMatchStateVersion, shouldRemoveMatch);
        }

        private static void ValidateProcessedArguments(int departedUserId, long committedMatchStateVersion)
        {
            if (departedUserId == InvalidUserId)
            {
                throw new ArgumentOutOfRangeException(nameof(departedUserId));
            }

            if (committedMatchStateVersion <= MinimumValidVersion)
            {
                throw new ArgumentOutOfRangeException(nameof(committedMatchStateVersion));
            }
        }
    }
}
