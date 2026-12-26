using System;

namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a lobby operation executed within the application core.
    /// </summary>
    public sealed class LobbyActionOutcome
    {
        private const int SuccessErrorCode = 0;
        private const string MissingFailureMessageError =
            "A failed lobby action outcome requires a non-empty descriptive error message.";

        private LobbyActionOutcome(int errorCode, string message)
        {
            IsSuccess = false;
            ErrorCode = errorCode;
            Message = message;
        }

        private LobbyActionOutcome(string message, LobbyRoomData lobby, LobbyParticipantData affectedPlayer)
        {
            IsSuccess = true;
            ErrorCode = SuccessErrorCode;
            Message = message;
            Lobby = lobby;
            AffectedPlayer = affectedPlayer;
            IsRoomDisbanded = false;
        }

        private LobbyActionOutcome(LobbyRoomData lobby, string message, LobbyParticipantData affectedPlayer)
        {
            IsSuccess = true;
            ErrorCode = SuccessErrorCode;
            Message = message;
            Lobby = lobby;
            AffectedPlayer = affectedPlayer;
            IsRoomDisbanded = true;
        }

        public bool IsSuccess { get; }

        public string Message { get; }

        public int ErrorCode { get; }

        public bool IsRoomDisbanded { get; }

        public LobbyRoomData Lobby { get; }

        public LobbyParticipantData AffectedPlayer { get; }

        public static LobbyActionOutcome CreateSucceeded(string message, LobbyRoomData lobby,
            LobbyParticipantData affectedPlayer = null)
        {
            if (lobby == null)
            {
                throw new ArgumentNullException(nameof(lobby));
            }

            return new LobbyActionOutcome(message, lobby, affectedPlayer);
        }

        public static LobbyActionOutcome CreateDisbanded(string message, LobbyRoomData lobby,
            LobbyParticipantData affectedPlayer = null)
        {
            if (lobby == null)
            {
                throw new ArgumentNullException(nameof(lobby));
            }

            return new LobbyActionOutcome(lobby, message, affectedPlayer);
        }

        public static LobbyActionOutcome CreateFailed(int errorCode, string message)
        {
            if (errorCode <= SuccessErrorCode)
            {
                throw new ArgumentOutOfRangeException(nameof(errorCode));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(MissingFailureMessageError, nameof(message));
            }

            return new LobbyActionOutcome(errorCode, message);
        }
    }
}
