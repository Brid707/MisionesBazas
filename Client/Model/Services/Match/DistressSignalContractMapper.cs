using DistressPassDirectionContract = Model.GameServices.DistressPassDirection;
using DistressSignalActionTypeContract = Model.GameServices.DistressSignalActionType;
using DistressSignalConfirmationContract = Model.GameServices.DistressSignalConfirmation;
using DistressSignalSnapshotContract = Model.GameServices.DistressSignalSnapshot;
using DistressSignalSubmissionContract = Model.GameServices.DistressSignalSubmission;

namespace Model.Services
{
    /// <summary>Translates the distress signal contracts to client models and back.</summary>
    /// <remarks>An unknown step becomes the completed one, which does not offer actions to the participant.</remarks>
    internal static class DistressSignalContractMapper
    {
        public static DistressSignalSnapshot MapDistressSignal(DistressSignalSnapshotContract distressSignal)
        {
            DistressSignalSnapshot mappedDistressSignal = null;
            if (distressSignal != null)
            {
                mappedDistressSignal = new DistressSignalSnapshot
                {
                    HasUsedDistressSignal = distressSignal.HasUsedDistressSignal,
                    IsInProgress = distressSignal.IsInProgress,
                    AgreedDirection = ContractEnumMapper.Map(distressSignal.AgreedDirection,
                        DistressPassDirection.None),
                    SubmittedParticipantUserIds = distressSignal.SubmittedParticipantUserIds,
                    InitiatorUserId = distressSignal.InitiatorUserId,
                    HasBeenRejected = distressSignal.HasBeenRejected,
                    CurrentStep = ContractEnumMapper.Map(distressSignal.CurrentStep, DistressSignalPhase.Completed),
                    VotedYesUserIds = distressSignal.VotedYesUserIds,
                    DirectionVotedUserIds = distressSignal.DirectionVotedUserIds
                };
            }
            return mappedDistressSignal;
        }

        public static DistressSignalConfirmation MapConfirmation(DistressSignalConfirmationContract confirmation)
        {
            DistressSignalConfirmation mappedConfirmation = null;
            if (confirmation != null)
            {
                mappedConfirmation = new DistressSignalConfirmation
                {
                    IsExecuted = confirmation.IsExecuted
                };
            }
            return mappedConfirmation;
        }

        public static DistressSignalSubmissionContract MapToContract(DistressSignalSubmission submission)
        {
            return new DistressSignalSubmissionContract
            {
                MatchId = submission.MatchId,
                LobbyCode = submission.LobbyCode,
                MissionAttemptId = submission.MissionAttemptId,
                CardIdToPass = submission.CardIdToPass,
                SelectedDirection = ContractEnumMapper.Map(submission.SelectedDirection,
                    DistressPassDirectionContract.None),
                IsVoteAccepted = submission.IsVoteAccepted,
                ActionType = ContractEnumMapper.Map(submission.ActionType, DistressSignalActionTypeContract.None)
            };
        }
    }
}
