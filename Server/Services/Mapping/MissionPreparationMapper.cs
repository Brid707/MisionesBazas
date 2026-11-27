using System;
using System.Collections.Generic;
using Application.Models;
using Domain;
using Services.DataContracts;
using TrickTakingMissions.Rules.Enums;
using ContractBlindResponse = Services.DataContracts.BlindObjectiveResponse;

namespace Services.Mapping
{
    internal static class MissionPreparationMapper
    {
        private static readonly IReadOnlyDictionary<MissionPreparationRejection, MissionPreparationFailureReason>
            FailuresByRejection = new Dictionary<MissionPreparationRejection, MissionPreparationFailureReason>
            {
                { MissionPreparationRejection.None, MissionPreparationFailureReason.None },
                { MissionPreparationRejection.InvalidSubmission, MissionPreparationFailureReason.InvalidSubmission },
                { MissionPreparationRejection.MatchUnavailable, MissionPreparationFailureReason.MatchUnavailable },
                {
                    MissionPreparationRejection.ParticipantNotAllowed,
                    MissionPreparationFailureReason.ParticipantNotAllowed
                },
                {
                    MissionPreparationRejection.WrongMissionAttempt,
                    MissionPreparationFailureReason.WrongMissionAttempt
                },
                {
                    MissionPreparationRejection.SubmissionIdentityReused,
                    MissionPreparationFailureReason.SubmissionIdentityReused
                },
                { MissionPreparationRejection.StageMismatch, MissionPreparationFailureReason.StageMismatch },
                { MissionPreparationRejection.StaleMatchState, MissionPreparationFailureReason.StaleMatchState },
                { MissionPreparationRejection.CaptainRequired, MissionPreparationFailureReason.CaptainRequired },
                { MissionPreparationRejection.InvalidTarget, MissionPreparationFailureReason.InvalidTarget },
                { MissionPreparationRejection.ResponsesPending, MissionPreparationFailureReason.ResponsesPending },
                { MissionPreparationRejection.AlreadyAnswered, MissionPreparationFailureReason.AlreadyAnswered },
                {
                    MissionPreparationRejection.RequestLimitReached,
                    MissionPreparationFailureReason.RequestLimitReached
                },
                {
                    MissionPreparationRejection.OperationUnavailable,
                    MissionPreparationFailureReason.OperationUnavailable
                }
            };

        internal static MissionPreparationRequest MapSubmission(HeartNineIdentificationSubmission submission)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                Action = MissionPreparationAction.IdentifyHeartNineOwner
            };
        }

        internal static MissionPreparationRequest MapSubmission(MissionTrickDistributionSubmission submission)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                FirstFourTricksWinnerParticipantUserId = submission.FirstFourTricksWinnerParticipantUserId,
                LastTrickWinnerParticipantUserId = submission.LastTrickWinnerParticipantUserId,
                Action = MissionPreparationAction.AssignTrickDistribution
            };
        }

        internal static MissionPreparationRequest MapSubmission(MissionRoleAssignmentSubmission submission)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                Action = MissionPreparationAction.AssignRole,
                SelectedParticipantUserId = submission.SelectedParticipantUserId
            };
        }

        internal static MissionPreparationRequest MapSubmission(BlindObjectiveResponseSubmission submission)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                MissionPreparationStageId = submission.MissionPreparationStageId,
                MissionPreparationSubmissionId = submission.MissionPreparationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                Action = MissionPreparationAction.RecordBlindResponse,
                Response = submission.Response == ContractBlindResponse.Yes
                    ? BlindObjectiveCapableResponse.Yes
                    : BlindObjectiveCapableResponse.No
            };
        }

        internal static MissionPreparationFailureReason MapRejection(MissionPreparationRejection rejection)
        {
            if (!FailuresByRejection.TryGetValue(rejection, out MissionPreparationFailureReason failureReason))
            {
                throw new ArgumentOutOfRangeException(nameof(rejection));
            }

            return failureReason;
        }
    }
}
