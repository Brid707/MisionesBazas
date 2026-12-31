using DepartureResolutionFaultContract = Model.GameServices.DepartureResolutionFault;
using DistressSignalFaultContract = Model.GameServices.DistressSignalFault;
using MatchAccessFaultContract = Model.GameServices.MatchAccessFault;
using MissionPreparationFaultContract = Model.GameServices.MissionPreparationFault;
using RadioCommunicationFaultContract = Model.GameServices.RadioCommunicationFault;

namespace Model.Services
{
    /// <summary>Translates the fault contracts of the match operations to client failures.</summary>
    /// <remarks>
    /// An unknown radio or preparation reason is final, because an unavailable operation would be sent again.
    /// </remarks>
    internal static class MatchFailureContractMapper
    {
        public static MatchAccessFault MapAccessFault(MatchAccessFaultContract fault)
        {
            MatchAccessFault mappedFault = null;
            if (fault != null)
            {
                mappedFault = new MatchAccessFault
                {
                    FailureReason = ContractEnumMapper.Map(fault.FailureReason,
                        MatchAccessFailureReason.OperationUnavailable)
                };
            }
            return mappedFault;
        }

        public static RadioCommunicationFailureReason? MapRadioFailure(RadioCommunicationFaultContract fault)
        {
            RadioCommunicationFailureReason? failureReason = null;
            if (fault != null)
            {
                failureReason = ContractEnumMapper.Map(fault.FailureReason,
                    RadioCommunicationFailureReason.InvalidSubmission);
            }
            return failureReason;
        }

        public static MissionPreparationFailureReason? MapPreparationFailure(MissionPreparationFaultContract fault)
        {
            MissionPreparationFailureReason? failureReason = null;
            if (fault != null)
            {
                failureReason = ContractEnumMapper.Map(fault.FailureReason,
                    MissionPreparationFailureReason.InvalidSubmission);
            }
            return failureReason;
        }

        public static DistressSignalFailureReason? MapDistressFailure(DistressSignalFaultContract fault)
        {
            DistressSignalFailureReason? failureReason = null;
            if (fault != null)
            {
                failureReason = ContractEnumMapper.Map(fault.FailureReason,
                    DistressSignalFailureReason.OperationUnavailable);
            }
            return failureReason;
        }

        public static DepartureResolutionFailureReason? MapDepartureFailure(DepartureResolutionFaultContract fault)
        {
            DepartureResolutionFailureReason? failureReason = null;
            if (fault != null)
            {
                failureReason = ContractEnumMapper.Map(fault.FailureReason,
                    DepartureResolutionFailureReason.OperationUnavailable);
            }
            return failureReason;
        }
    }
}
