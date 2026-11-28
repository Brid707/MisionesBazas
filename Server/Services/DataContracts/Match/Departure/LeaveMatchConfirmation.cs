using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Confirms that the server processed a participant's exit from an active match.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public sealed class LeaveMatchConfirmation
    {
        [DataMember(Order = 1)]
        public bool IsProcessed { get; set; }

        [DataMember(Order = 2)]
        public MatchDepartureOutcomeStatus ResolutionStatus { get; set; }
    }
}
