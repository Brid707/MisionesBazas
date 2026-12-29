using Model.GameServices;

namespace Model.Services
{
    public sealed class MatchClientFailureDetail
    {
        public MatchClientFailureKind FailureKind { get; set; }

        public string Message { get; set; }

        public MatchAccessFailureReason? AccessFailureReason { get; set; }

        public MatchAccessFault AccessFault { get; set; }

        public RadioCommunicationFailureReason? RadioFailureReason { get; set; }

        public MissionPreparationFailureReason? PreparationFailureReason { get; set; }

        public DistressSignalFailureReason? DistressFailureReason { get; set; }

        public DepartureResolutionFailureReason? DepartureFailureReason { get; set; }
    }
}
