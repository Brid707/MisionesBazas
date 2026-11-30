using System.Collections.Generic;

using Application.Models;

namespace Application.Ports
{
    /// <summary>Persists per-mission experience grants and reads player level rankings.</summary>
    public interface IExperienceRepository
    {
        void GrantMissionExperience(MissionExperienceGrantRequest request);

        IReadOnlyList<PlayerLevelRankingEntry> GetPlayerLeaderboard(int maxEntries);
    }
}
