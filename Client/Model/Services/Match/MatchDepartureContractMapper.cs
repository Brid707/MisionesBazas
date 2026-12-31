using DepartureResolutionConfirmationContract = Model.GameServices.DepartureResolutionConfirmation;
using DepartureResolutionVoteSubmissionContract = Model.GameServices.DepartureResolutionVoteSubmission;
using LeaveMatchConfirmationContract = Model.GameServices.LeaveMatchConfirmation;
using MatchDepartureResolutionSnapshotContract = Model.GameServices.MatchDepartureResolutionSnapshot;
using MatchDepartureVoteOptionContract = Model.GameServices.MatchDepartureVoteOption;

namespace Model.Services
{
    /// <summary>Translates the match departure contracts to client models and back.</summary>
    internal static class MatchDepartureContractMapper
    {
        public static MatchDepartureResolutionSnapshot MapResolution(
            MatchDepartureResolutionSnapshotContract resolution)
        {
            MatchDepartureResolutionSnapshot mappedResolution = null;
            if (resolution != null)
            {
                mappedResolution = new MatchDepartureResolutionSnapshot
                {
                    IsVotingActive = resolution.IsVotingActive,
                    DepartedUserId = resolution.DepartedUserId,
                    RemainingParticipantsCount = resolution.RemainingParticipantsCount,
                    VotedUserIds = resolution.VotedUserIds
                };
            }
            return mappedResolution;
        }

        public static DepartureResolutionConfirmation MapVoteConfirmation(
            DepartureResolutionConfirmationContract confirmation)
        {
            DepartureResolutionConfirmation mappedConfirmation = null;
            if (confirmation != null)
            {
                mappedConfirmation = new DepartureResolutionConfirmation
                {
                    ResolutionStatus = ContractEnumMapper.Map(confirmation.ResolutionStatus,
                        MatchDepartureOutcomeStatus.None)
                };
            }
            return mappedConfirmation;
        }

        public static LeaveMatchConfirmation MapLeaveConfirmation(LeaveMatchConfirmationContract confirmation)
        {
            LeaveMatchConfirmation mappedConfirmation = null;
            if (confirmation != null)
            {
                mappedConfirmation = new LeaveMatchConfirmation
                {
                    IsProcessed = confirmation.IsProcessed
                };
            }
            return mappedConfirmation;
        }

        public static DepartureResolutionVoteSubmissionContract MapToContract(
            DepartureResolutionVoteSubmission submission)
        {
            return new DepartureResolutionVoteSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                SelectedOption = ContractEnumMapper.Map(submission.SelectedOption,
                    MatchDepartureVoteOptionContract.None)
            };
        }
    }
}
