using System;
using System.Collections.Generic;
using Application.Ports;
using Domain;
using TrickTakingMissions.Rules.Enums;

namespace Application.Models
{
    public sealed class MatchSpecialPreparationState
    {
        private readonly IIdentifierGenerator _identifierGenerator;

        public MatchSpecialPreparationState(IIdentifierGenerator identifierGenerator)
        {
            _identifierGenerator = identifierGenerator;
        }

        public Guid MissionPreparationStageId { get; private set; }

        public long PreparationStageOpenedVersion { get; private set; }

        public IReadOnlyDictionary<byte, BlindObjectiveCapableResponse> BlindResponsesBySeat { get; private set; } =
            new Dictionary<byte, BlindObjectiveCapableResponse>();

        public Dictionary<Guid, ProcessedMissionPreparation> ProcessedPreparationSubmissions { get; } =
            new Dictionary<Guid, ProcessedMissionPreparation>();

        public Dictionary<int, MatchActionRequestBudget> PreparationBudgetsByParticipant { get; } =
            new Dictionary<int, MatchActionRequestBudget>();

        public MissionPreparationCommit CommitSpecialPreparation(SpecialPreparationCommitContext context)
        {
            var commit = new MissionPreparationCommit
            {
                MissionPreparationSubmissionId = context.Request.MissionPreparationSubmissionId,
                CommittedMatchStateVersion = context.CommittedVersion,
                HasStateChanged = true
            };
            var retained = new ProcessedMissionPreparation
            {
                ParticipantUserId = context.ParticipantUserId,
                Request = context.Request,
                Commit = commit
            };
            Guid nextStageId = context.PreparedChange.HasStageChanged
                ? _identifierGenerator.GenerateGuid()
                : MissionPreparationStageId;
            ProcessedPreparationSubmissions.Add(context.Request.MissionPreparationSubmissionId, retained);
            BlindResponsesBySeat = context.PreparedChange.ResponsesBySeat;
            if (context.PreparedChange.HasStageChanged)
            {
                MissionPreparationStageId = nextStageId;
                PreparationStageOpenedVersion = context.CommittedVersion;
            }
            return commit;
        }

        public void ResetSpecialPreparationState(long matchStateVersion, bool isInitialAttempt)
        {
            MissionPreparationStageId = _identifierGenerator.GenerateGuid();
            PreparationStageOpenedVersion = matchStateVersion + (isInitialAttempt ? 0 : 1);
            BlindResponsesBySeat = new Dictionary<byte, BlindObjectiveCapableResponse>();
            ProcessedPreparationSubmissions.Clear();
        }
    }
}
