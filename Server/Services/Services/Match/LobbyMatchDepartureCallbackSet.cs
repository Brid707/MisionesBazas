using System;
using Application.Models;

namespace Services.Services
{
    /// <summary>Groups the room operations needed to process a participant leaving a match.</summary>
    internal sealed class LobbyMatchDepartureCallbackSet
    {
        public Action<string, long> BroadcastMatchStateChanged { get; set; }

        public Action EnsureSessionBudget { get; set; }

        public Action<string, int> EnsureParticipantAllowed { get; set; }

        public Action<string> ForgetCallbackRoom { get; set; }

        public Action<LobbyActionOutcome, int> NotifyMatchReturnedToLobby { get; set; }

        public Action<LobbyActionOutcome> PublishLobbyState { get; set; }

        public Action<string, int> UnregisterParticipantCallback { get; set; }
    }
}
