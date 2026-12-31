using System;

namespace Model.Services
{
    /// <summary>Confirms that the server processed a mission preparation request.</summary>
    public sealed class MissionPreparationConfirmation
    {
        public Guid MissionPreparationSubmissionId { get; set; }
    }
}
