using CardPlayDecisionContract = Model.GameServices.CardPlayDecision;
using CardPlaySubmissionContract = Model.GameServices.CardPlaySubmission;
using MissionObjectiveDraftActionContract = Model.GameServices.MissionObjectiveDraftAction;
using MissionObjectiveDraftDecisionContract = Model.GameServices.MissionObjectiveDraftDecision;
using MissionObjectiveDraftSubmissionContract = Model.GameServices.MissionObjectiveDraftSubmission;
using MissionRetryDecisionContract = Model.GameServices.MissionRetryDecision;
using MissionRetrySubmissionContract = Model.GameServices.MissionRetrySubmission;

namespace Model.Services
{
    /// <summary>Translates the card play, draft and retry contracts to client models and back.</summary>
    internal static class MatchDecisionContractMapper
    {
        public static CardPlayDecision MapCardPlayDecision(CardPlayDecisionContract decision)
        {
            CardPlayDecision mappedDecision = null;
            if (decision != null)
            {
                mappedDecision = new CardPlayDecision
                {
                    CardPlaySubmissionId = decision.CardPlaySubmissionId,
                    IsAccepted = decision.IsAccepted,
                    RejectionReason = ContractEnumMapper.Map(decision.RejectionReason,
                        MatchRejectionReason.MatchUnavailable)
                };
            }
            return mappedDecision;
        }

        public static MissionObjectiveDraftDecision MapDraftDecision(MissionObjectiveDraftDecisionContract decision)
        {
            MissionObjectiveDraftDecision mappedDecision = null;
            if (decision != null)
            {
                mappedDecision = new MissionObjectiveDraftDecision
                {
                    ObjectiveDraftSubmissionId = decision.ObjectiveDraftSubmissionId,
                    IsAccepted = decision.IsAccepted,
                    RejectionReason = ContractEnumMapper.Map(decision.RejectionReason,
                        MissionObjectiveDraftRejectionReason.InvalidSubmission),
                    HasCompletedSelectionFreeCycle = decision.HasCompletedSelectionFreeCycle
                };
            }
            return mappedDecision;
        }

        public static MissionRetryDecision MapRetryDecision(MissionRetryDecisionContract decision)
        {
            MissionRetryDecision mappedDecision = null;
            if (decision != null)
            {
                mappedDecision = new MissionRetryDecision
                {
                    IsAccepted = decision.IsAccepted,
                    RejectionReason = ContractEnumMapper.Map(decision.RejectionReason,
                        MissionRetryRejectionReason.RetryUnavailable)
                };
            }
            return mappedDecision;
        }

        public static CardPlaySubmissionContract MapToContract(CardPlaySubmission submission)
        {
            return new CardPlaySubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                CardPlaySubmissionId = submission.CardPlaySubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                CardId = submission.CardId,
                MissionAttemptId = submission.MissionAttemptId
            };
        }

        public static MissionObjectiveDraftSubmissionContract MapToContract(MissionObjectiveDraftSubmission submission)
        {
            return new MissionObjectiveDraftSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                ObjectiveDraftSubmissionId = submission.ObjectiveDraftSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                ObjectiveDraftAction = ContractEnumMapper.Map(submission.ObjectiveDraftAction,
                    MissionObjectiveDraftActionContract.Unspecified),
                SelectedMissionObjectiveId = submission.SelectedMissionObjectiveId
            };
        }

        public static MissionRetrySubmissionContract MapToContract(MissionRetrySubmission submission)
        {
            return new MissionRetrySubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionRetrySubmissionId = submission.MissionRetrySubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion
            };
        }
    }
}
