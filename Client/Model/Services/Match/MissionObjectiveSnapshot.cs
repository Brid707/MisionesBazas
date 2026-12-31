using System;

namespace Model.Services
{
    /// <summary>Describes an objective of the mission and its assignment.</summary>
    public sealed class MissionObjectiveSnapshot
    {
        public Guid MissionObjectiveId { get; set; }

        public int? CardId { get; set; }

        public MissionObjectiveToken Token { get; set; }

        public int? AssignedPlayerUserId { get; set; }

        public MissionObjectiveStatus Status { get; set; }

        public int? CompletedAtTrickNumber { get; set; }
    }
}
