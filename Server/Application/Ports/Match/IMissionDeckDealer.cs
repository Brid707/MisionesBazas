using System.Collections.Generic;
using Domain;

namespace Application.Ports
{
    /// <summary>Provides an independently shuffled, separated normal and special card deal.</summary>
    public interface IMissionDeckDealer
    {
        MissionDeal CreateMissionDeal(int participantCount);

        IReadOnlyList<MissionObjective> CreateMissionObjectives(MissionDefinition definition);
    }
}
