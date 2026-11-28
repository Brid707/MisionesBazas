using System.Runtime.Serialization;

namespace Services.DataContracts
{
    /// <summary>Confirms the processing status of a post-departure resolution vote.</summary>
    [DataContract(Namespace = "http://schemas.datacontract.org/2004/07/Gameplay")]
    public sealed class DepartureResolutionConfirmation
    {
        [DataMember(Order = 1)]
        public MatchDepartureOutcomeStatus ResolutionStatus { get; set; }

        [DataMember(Order = 2)]
        public long CommittedMatchStateVersion { get; set; }
    }
}
