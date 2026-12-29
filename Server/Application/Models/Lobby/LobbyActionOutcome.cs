using System;

namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a lobby operation executed within the application core.
    /// </summary>
    public sealed class LobbyActionOutcome
    {
        private LobbyActionOutcome(LobbyFailureReason failureReason)
        {
            IsSuccess = false;
            FailureReason = failureReason;
        }

        private LobbyActionOutcome(LobbyRoomData lobby, LobbyParticipantData affectedPlayer, bool isRoomDisbanded)
        {
            IsSuccess = true;
            FailureReason = LobbyFailureReason.None;
            Lobby = lobby;
            AffectedPlayer = affectedPlayer;
            IsRoomDisbanded = isRoomDisbanded;
        }

        public bool IsSuccess { get; }

        public LobbyFailureReason FailureReason { get; }

        public bool IsRoomDisbanded { get; }

        public LobbyRoomData Lobby { get; }

        public LobbyParticipantData AffectedPlayer { get; }

        public static LobbyActionOutcome CreateSucceeded(LobbyRoomData lobby,
            LobbyParticipantData affectedPlayer = null)
        {
            if (lobby == null)
            {
                throw new ArgumentNullException(nameof(lobby));
            }

            return new LobbyActionOutcome(lobby, affectedPlayer, false);
        }

        public static LobbyActionOutcome CreateDisbanded(LobbyRoomData lobby,
            LobbyParticipantData affectedPlayer = null)
        {
            if (lobby == null)
            {
                throw new ArgumentNullException(nameof(lobby));
            }

            return new LobbyActionOutcome(lobby, affectedPlayer, true);
        }

        public static LobbyActionOutcome CreateFailed(LobbyFailureReason failureReason)
        {
            if (failureReason == LobbyFailureReason.None)
            {
                throw new ArgumentOutOfRangeException(nameof(failureReason));
            }

            return new LobbyActionOutcome(failureReason);
        }
    }
}
