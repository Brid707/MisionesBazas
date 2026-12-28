using System;

namespace Model.Services
{
    /// <summary>Extends the match requests with the state that the owning lobby channel must keep in step.</summary>
    public interface ILobbyMatchClient : IMatchClient, IDisposable
    {
        /// <summary>Publishes a match change pushed by the server.</summary>
        void NotifyMatchStateChanged(long matchStateVersion);

        /// <summary>Tells whether the open channel still observes the given mission attempt.</summary>
        bool IsMatchParticipantConnected(Guid matchId, int missionAttemptId);

        /// <summary>Forgets the observed match after the room returns to its waiting state.</summary>
        void ResetObservedMatch();
    }
}
