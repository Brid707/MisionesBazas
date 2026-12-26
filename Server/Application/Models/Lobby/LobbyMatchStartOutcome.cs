using System;

namespace Application.Models
{
    /// <summary>Represents whether a lobby successfully transitioned into an active match.</summary>
    public sealed class LobbyMatchStartOutcome
    {
        private const int UnassignedGameId = 0;

        private LobbyMatchStartOutcome(bool isStarted, int gameId)
        {
            IsStarted = isStarted;
            GameId = gameId;
        }

        public bool IsStarted { get; }

        public int GameId { get; }

        public static LobbyMatchStartOutcome CreateStarted(int gameId)
        {
            if (gameId <= UnassignedGameId)
            {
                throw new ArgumentOutOfRangeException(nameof(gameId));
            }

            return new LobbyMatchStartOutcome(true, gameId);
        }

        public static LobbyMatchStartOutcome CreateNotStarted()
        {
            return new LobbyMatchStartOutcome(false, UnassignedGameId);
        }
    }
}
