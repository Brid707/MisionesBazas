using System;
using Application.Models;

namespace Services.Services
{
    internal sealed class LobbyMatchDepartureCallbacks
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
