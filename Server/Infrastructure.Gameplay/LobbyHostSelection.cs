using System;
using System.Collections.Generic;

using Application.Ports;

namespace Infrastructure.Gameplay
{
    /// <summary>Chooses uniformly among supplied participants using a synchronized random source.</summary>
    public sealed class LobbyHostSelection : ILobbyHostSelection
    {
        private const int NoHostSelectedUserId = 0;
        private const int MinimumEligibleParticipantCount = 0;

        private readonly Random _hostSelectionRandom = new Random();
        private readonly object _hostSelectionLock = new object();

        public int SelectHostUserId(IReadOnlyList<int> eligibleParticipantUserIds)
        {
            int selectedHostUserId = NoHostSelectedUserId;
            lock (_hostSelectionLock)
            {
                if (eligibleParticipantUserIds.Count > MinimumEligibleParticipantCount)
                {
                    selectedHostUserId = eligibleParticipantUserIds[
                        _hostSelectionRandom.Next(eligibleParticipantUserIds.Count)];
                }
            }

            return selectedHostUserId;
        }
    }
}
