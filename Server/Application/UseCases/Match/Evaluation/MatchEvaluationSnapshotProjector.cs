using Application.Models;
using TrickTakingMissions.Rules.Enums;

namespace Application.UseCases
{
    internal static class MatchEvaluationSnapshotProjector
    {
        internal static MissionEvaluationSnapshot CreateMissionEvaluation(MatchState matchState)
        {
            return new MissionEvaluationSnapshot
            {
                MissionAttemptId = matchState.MissionAttempt.MissionAttemptId,
                LastEvaluatedTrickNumber = matchState.LastEvaluatedTrickNumber,
                MissionAttemptStatus = matchState.LastMissionEvaluation == null
                    ? MissionAttemptEvaluationStatus.NotEvaluated
                    : MissionEvaluationMapper.MapAttemptStatus(matchState.MissionAttempt.Status),
                MissionFailureReason = matchState.LastMissionEvaluation == null
                    ? MissionEvaluationFailureReason.None
                    : MissionEvaluationMapper.MapFailureReason(matchState.LastMissionEvaluation.FailureCode),
                EarnedXp = matchState.MissionAttempt.Status == MissionAttemptStatus.Succeeded
                    ? matchState.LastMissionEarnedXp
                    : 0,
                HasExperienceStorageIssue = matchState.HasExperienceStorageIssue
            };
        }
    }
}
