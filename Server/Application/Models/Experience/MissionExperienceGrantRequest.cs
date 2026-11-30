using System;
using System.Collections.Generic;

namespace Application.Models
{
    /// <summary>Groups the inputs required to persist experience earned from a completed mission.</summary>
    public sealed class MissionExperienceGrantRequest
    {
        public Guid MatchId { get; set; }

        public int MissionNumber { get; set; }

        public int XpPerPlayer { get; set; }

        public IReadOnlyList<int> EligibleUserIds { get; set; }
    }
}
