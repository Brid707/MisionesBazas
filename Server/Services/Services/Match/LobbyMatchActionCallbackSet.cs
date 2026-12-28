using System;

namespace Services.Services
{
    /// <summary>Groups the room operations that every match action service requests from the lobby service.</summary>
    internal sealed class LobbyMatchActionCallbackSet
    {
        public Action<string, long> BroadcastMatchStateChanged { get; set; }

        public Action EnsureSessionBudget { get; set; }

        public Action<string, int> EnsureParticipantAllowed { get; set; }
    }
}
