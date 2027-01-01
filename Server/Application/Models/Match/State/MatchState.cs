using System;
using System.Collections.Generic;
using System.Linq;
using Application.Ports;
using Domain;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace Application.Models
{
    /// <summary>Owns server-only hands and decisions; never serialize or return this object.</summary>
    public sealed class MatchState
    {
        private const long InitialMatchStateVersion = 1;
        private const int InitialTrickNumber = 1;

        private readonly IIdentifierGenerator _identifierGenerator;

        public MatchState(MatchStartContext startContext, IIdentifierGenerator identifierGenerator)
        {
            if (startContext == null)
            {
                throw new ArgumentNullException(nameof(startContext));
            }

            _identifierGenerator = identifierGenerator;
            MatchId = identifierGenerator.GenerateGuid();
            SpecialPreparationState = new MatchSpecialPreparationState(identifierGenerator);
            TransitionState = new MatchTransitionState(identifierGenerator);
            LobbyInstanceId = startContext.LobbyInstanceId;
            TargetMissionCount = startContext.TargetMissionCount;
            ParticipantUserIds = startContext.ParticipantUserIds != null
                ? (int[])startContext.ParticipantUserIds.Clone()
                : Array.Empty<int>();
        }

        public MissionAttemptState MissionAttempt { get; private set; }

        public MissionEvaluationResult LastMissionEvaluation { get; private set; }

        public MissionTrickStatistics TrickStatistics { get; private set; } = new MissionTrickStatistics();

        public int LastEvaluatedTrickNumber { get; private set; }

        public HashSet<int> RewardedMissionNumbers { get; } = new HashSet<int>();

        public int LastMissionEarnedXp { get; private set; }

        public bool HasExperienceStorageIssue { get; private set; }

        public Guid CurrentObjectiveDraftSubmissionId { get; private set; }

        public Dictionary<int, Queue<Guid>> ObjectiveDraftHistoriesByParticipant { get; } =
            new Dictionary<int, Queue<Guid>>();

        public Dictionary<Guid, int> ObjectiveCardIdsByObjectiveId { get; private set; } = new Dictionary<Guid, int>();

        public Dictionary<Guid, ProcessedObjectiveDraft> ProcessedObjectiveDrafts { get; } =
            new Dictionary<Guid, ProcessedObjectiveDraft>();

        public Dictionary<int, MatchActionRequestBudget> ObjectiveDraftBudgetsByParticipant { get; } =
            new Dictionary<int, MatchActionRequestBudget>();

        public Guid LobbyInstanceId { get; init; }

        public int TargetMissionCount { get; init; }

        public Guid MatchId { get; }

        public long MatchStateVersion { get; private set; } = InitialMatchStateVersion;

        public int[] ParticipantUserIds { get; private set; }

        public List<int>[] PlayerHandCardIdsBySeat { get; private set; }

        public List<int>[] WonCardIdsBySeat { get; private set; }

        public int[] WonTrickCountsBySeat { get; private set; }

        public int CurrentTurnPlayerSeat { get; private set; }

        public int MissionCaptainSeat { get; private set; }

        public int CurrentTrickNumber { get; private set; } = InitialTrickNumber;

        public int MaximumMissionTrickCount { get; private set; }

        public bool IsDealCompleted { get; private set; }

        public List<MatchCardPlay> CurrentTrickCardPlays { get; } = new List<MatchCardPlay>();

        public MatchCardPlay[] LastCompletedTrickCardPlays { get; private set; } = Array.Empty<MatchCardPlay>();

        public int LastTrickWinnerUserId { get; private set; }

        public List<MatchCardPlay> CapturedCardPlays { get; } = new List<MatchCardPlay>();

        public Dictionary<Guid, ProcessedCardPlay> ProcessedCardPlayDecisionsBySubmissionId { get; } =
            new Dictionary<Guid, ProcessedCardPlay>();

        public Dictionary<byte, int> PendingDistressPassCardIdsBySeat { get; } =
            new Dictionary<byte, int>();

        public Dictionary<byte, PassDirection> PendingDistressDirectionsBySeat { get; } =
            new Dictionary<byte, PassDirection>();

        public DistressSignalStep DistressStep { get; private set; }

        public HashSet<byte> DistressUsageYesVotesBySeat { get; } = new HashSet<byte>();

        public Dictionary<byte, PassDirection> DistressDirectionVotesBySeat { get; } =
            new Dictionary<byte, PassDirection>();

        public int? DistressInitiatorUserId { get; private set; }

        public PassDirection? DistressAgreedDirection { get; private set; }

        public bool HasDistressBeenRejected { get; private set; }

        public bool HasAppliedDistressPenaltyInCurrentMission { get; private set; }

        public MatchRadioCommunicationState RadioState { get; } = new MatchRadioCommunicationState();

        public MatchSpecialPreparationState SpecialPreparationState { get; }

        public MatchTransitionState TransitionState { get; }

        public MatchDepartureResolutionState DepartureState { get; } = new MatchDepartureResolutionState();

        public MatchReconnectionState ReconnectionState { get; } = new MatchReconnectionState();

        public Dictionary<int, CommittedRadioCommunication> RadioCommunicationsByParticipantUserId =>
            RadioState.RadioCommunicationsByParticipantUserId;

        public Dictionary<Guid, CommittedRadioCommunication> ProcessedRadioCommunicationsBySubmissionId =>
            RadioState.ProcessedRadioCommunicationsBySubmissionId;

        public Dictionary<int, MatchActionRequestBudget> RadioBudgetsByParticipantUserId =>
            RadioState.RadioBudgetsByParticipantUserId;

        public Guid MissionPreparationStageId => SpecialPreparationState.MissionPreparationStageId;

        public long PreparationStageOpenedVersion => SpecialPreparationState.PreparationStageOpenedVersion;

        public IReadOnlyDictionary<byte, BlindObjectiveCapableResponse> BlindResponsesBySeat =>
            SpecialPreparationState.BlindResponsesBySeat;

        public Dictionary<Guid, ProcessedMissionPreparation> ProcessedPreparationSubmissions =>
            SpecialPreparationState.ProcessedPreparationSubmissions;

        public Dictionary<int, MatchActionRequestBudget> PreparationBudgetsByParticipant =>
            SpecialPreparationState.PreparationBudgetsByParticipant;

        public MissionTransitionScheduleStatus MissionTransitionStatus => TransitionState.MissionTransitionStatus;

        public MissionTransitionAction TransitionAction => TransitionState.TransitionAction;

        public int DestinationMissionNumber => TransitionState.DestinationMissionNumber;

        public bool HasStartedTransitionExecution => TransitionState.HasStartedTransitionExecution;

        public Guid MissionTransitionScheduleId => TransitionState.MissionTransitionScheduleId;

        public long MissionTransitionDeadlineMilliseconds => TransitionState.MissionTransitionDeadlineMilliseconds;

        public long MissionTransitionConnectionVersion => TransitionState.MissionTransitionConnectionVersion;

        public int[] MissingTransitionParticipantUserIds => TransitionState.MissingTransitionParticipantUserIds;

        internal void AdvanceStateVersion()
        {
            MatchStateVersion++;
        }

        internal RadioCommunicationCommit CommitRadioCommunication(CommittedRadioCommunication communication)
        {
            MatchStateVersion++;
            return RadioState.CommitRadioCommunication(communication, MatchStateVersion);
        }

        internal MissionPreparationCommit CommitSpecialPreparation(MissionPreparationRequest request,
            int participantUserId, SpecialPreparationChange preparedChange)
        {
            long committedVersion = MatchStateVersion + 1;
            var commitContext = new SpecialPreparationCommitContext
            {
                Request = request,
                ParticipantUserId = participantUserId,
                PreparedChange = preparedChange,
                CommittedVersion = committedVersion
            };
            MissionPreparationCommit commit = SpecialPreparationState.CommitSpecialPreparation(commitContext);
            MissionAttempt = preparedChange.UpdatedAttempt;
            MatchStateVersion = commit.CommittedMatchStateVersion;
            return commit;
        }

        private void ResetSpecialPreparationState(bool isInitialAttempt)
        {
            TrickStatistics = new MissionTrickStatistics();
            SpecialPreparationState.ResetSpecialPreparationState(MatchStateVersion, isInitialAttempt);
        }

        internal void InitializePreparedMissionAttempt(PreparedMissionAttempt preparedAttempt)
        {
            ApplyPreparedMissionAttempt(preparedAttempt);
        }

        internal void ConfigureMissionTransition(MissionTransitionAction transitionAction, int destinationMissionNumber)
        {
            TransitionState.ConfigureMissionTransition(transitionAction, destinationMissionNumber);
        }

        internal void SetMissionTransitionSchedule(MissionTransitionScheduleStatus status,
            MatchParticipantPresence presence, long deadlineMilliseconds)
        {
            TransitionState.SetMissionTransitionSchedule(status, presence, deadlineMilliseconds);
            MatchStateVersion++;
        }

        internal void ReserveMissionTransitionPreparation()
        {
            TransitionState.ReserveMissionTransitionPreparation();
            MatchStateVersion++;
        }

        internal void MarkTransitionExecutionStarted()
        {
            TransitionState.MarkTransitionExecutionStarted();
        }

        internal void CommitScheduledMissionTransition(PreparedMissionAttempt preparedAttempt)
        {
            ApplyPreparedMissionAttempt(preparedAttempt);
            MatchStateVersion++;
        }

        internal bool HasRewardedMission(int missionNumber)
        {
            return RewardedMissionNumbers.Contains(missionNumber);
        }

        internal void RecordMissionExperienceReward(int missionNumber, int earnedXp)
        {
            if (RewardedMissionNumbers.Add(missionNumber))
            {
                LastMissionEarnedXp = earnedXp;
            }
        }

        internal void RecordExperienceStorageIssue(int missionNumber)
        {
            if (MissionAttempt.MissionNumber == missionNumber)
            {
                HasExperienceStorageIssue = true;
            }
        }

        internal void RestartAttemptWithRemainingParticipants(int[] remainingParticipantUserIds,
            PreparedMissionAttempt preparedAttempt)
        {
            ParticipantUserIds = (int[])remainingParticipantUserIds.Clone();
            MissionAttempt = null;
            ApplyPreparedMissionAttempt(preparedAttempt);
            DepartureState.Clear();
            ReconnectionState.Clear();
            MatchStateVersion++;
        }

        private void ApplyPreparedMissionAttempt(PreparedMissionAttempt preparedAttempt)
        {
            bool isInitialAttempt = MissionAttempt == null;
            bool isSameMissionRetry = !isInitialAttempt &&
                MissionAttempt.MissionNumber == preparedAttempt.MissionAttempt.MissionNumber;
            if (!isSameMissionRetry)
            {
                HasAppliedDistressPenaltyInCurrentMission = false;
            }

            MissionAttempt = preparedAttempt.MissionAttempt;
            ResetSpecialPreparationState(isInitialAttempt);
            PlayerHandCardIdsBySeat = preparedAttempt.PlayerHandCardIdsBySeat;
            WonCardIdsBySeat = preparedAttempt.WonCardIdsBySeat;
            WonTrickCountsBySeat = preparedAttempt.WonTrickCountsBySeat;
            ObjectiveCardIdsByObjectiveId = preparedAttempt.ObjectiveCardIdsByObjectiveId;
            CurrentObjectiveDraftSubmissionId = preparedAttempt.ObjectiveDraftSubmissionId;
            MaximumMissionTrickCount = preparedAttempt.MaximumMissionTrickCount;
            MissionCaptainSeat = preparedAttempt.MissionAttempt.CaptainSeat;
            CurrentTurnPlayerSeat = MissionCaptainSeat;
            CurrentTrickNumber = InitialTrickNumber;
            LastTrickWinnerUserId = 0;
            LastEvaluatedTrickNumber = 0;
            LastMissionEvaluation = null;
            LastMissionEarnedXp = 0;
            HasExperienceStorageIssue = false;
            IsDealCompleted = false;
            TransitionState.Reset(MissionAttempt.MissionNumber);
            LastCompletedTrickCardPlays = Array.Empty<MatchCardPlay>();
            CurrentTrickCardPlays.Clear();
            CapturedCardPlays.Clear();
            ProcessedCardPlayDecisionsBySubmissionId.Clear();
            RadioState.Clear();
            ProcessedObjectiveDrafts.Clear();
            ObjectiveDraftHistoriesByParticipant.Clear();
            ResetDistressState();
            HasDistressBeenRejected = false;
            DepartureState.Clear();
            ReconnectionState.Clear();
        }

        public void BeginDistressUsageVote(int initiatorUserId, byte initiatorSeat)
        {
            DistressStep = DistressSignalStep.VotingToUse;
            DistressInitiatorUserId = initiatorUserId;
            HasDistressBeenRejected = false;
            DistressUsageYesVotesBySeat.Clear();
            DistressUsageYesVotesBySeat.Add(initiatorSeat);
            MatchStateVersion++;
        }

        internal void RecordDistressUsageAcceptVote(byte participantSeat)
        {
            DistressUsageYesVotesBySeat.Add(participantSeat);
            if (DistressUsageYesVotesBySeat.Count >= ParticipantUserIds.Length)
            {
                DistressStep = DistressSignalStep.VotingDirection;
                DistressDirectionVotesBySeat.Clear();
            }

            MatchStateVersion++;
        }

        internal void BeginDistressCardSelection(PassDirection agreedDirection)
        {
            DistressAgreedDirection = agreedDirection;
            DistressStep = DistressSignalStep.SelectingCard;
            PendingDistressPassCardIdsBySeat.Clear();
            MatchStateVersion++;
        }

        internal void RejectDistressSignal()
        {
            ResetDistressState();
            HasDistressBeenRejected = true;
            MatchStateVersion++;
        }

        public void MarkDistressPenaltyApplied()
        {
            HasAppliedDistressPenaltyInCurrentMission = true;
        }

        internal void CommitDistressCardExchange(IReadOnlyList<IReadOnlyList<Card>> updatedHandsBySeat,
            int updatedAttemptNumber)
        {
            for (int seatIndex = 0; seatIndex < ParticipantUserIds.Length; seatIndex++)
            {
                PlayerHandCardIdsBySeat[seatIndex] = updatedHandsBySeat[seatIndex]
                    .Select(card => card.IdCard)
                    .ToList();
            }

            HasAppliedDistressPenaltyInCurrentMission = true;
            CommitMissionAttemptUpdate(MissionAttempt with
            {
                HasUsedDistressSignal = true,
                AttemptNumber = updatedAttemptNumber
            });
            ResetDistressState();
            HasDistressBeenRejected = false;
        }

        public void ResetDistressState()
        {
            DistressStep = DistressSignalStep.None;
            PendingDistressPassCardIdsBySeat.Clear();
            PendingDistressDirectionsBySeat.Clear();
            DistressUsageYesVotesBySeat.Clear();
            DistressDirectionVotesBySeat.Clear();
            DistressInitiatorUserId = null;
            DistressAgreedDirection = null;
        }

        public void CommitMissionAttemptUpdate(MissionAttemptState missionAttempt)
        {
            MissionAttempt = missionAttempt;
            MatchStateVersion++;
        }

        public void CommitObjectiveDraft(MissionAttemptState missionAttempt)
        {
            SetMissionAttempt(missionAttempt);
            MatchStateVersion++;
        }

        internal void AdvanceTrickPlay(int participantSeat, MatchCardPlay acceptedPlay, int nextTurnPlayerSeat)
        {
            PlayerHandCardIdsBySeat[participantSeat].Remove(acceptedPlay.CardId);
            CurrentTrickCardPlays.Add(acceptedPlay);
            CurrentTurnPlayerSeat = nextTurnPlayerSeat;
            MatchStateVersion++;
        }

        internal void CommitCompletedTrickPlay(int participantSeat, int playedCardId,
            CompletedTrickResolution completedTrick)
        {
            PlayerHandCardIdsBySeat[participantSeat].Remove(playedCardId);
            CommitCompletedTrick(completedTrick);
            MatchStateVersion++;
        }

        internal void CommitCompletedTrick(CompletedTrickResolution completedTrick)
        {
            TrickStatistics = completedTrick.TrickStatistics;
            CurrentTurnPlayerSeat = completedTrick.WinningParticipantSeat;
            LastTrickWinnerUserId = ParticipantUserIds[completedTrick.WinningParticipantSeat];
            WonTrickCountsBySeat[completedTrick.WinningParticipantSeat]++;
            WonCardIdsBySeat[completedTrick.WinningParticipantSeat].AddRange(
                completedTrick.CompletedTrickCardPlays.Select(play => play.CardId));
            LastCompletedTrickCardPlays = completedTrick.CompletedTrickCardPlays;
            CapturedCardPlays.AddRange(completedTrick.CompletedTrickCardPlays);
            CurrentTrickCardPlays.Clear();
            MissionAttempt = completedTrick.UpdatedMissionAttempt;
            LastMissionEvaluation = completedTrick.MissionEvaluation;
            LastEvaluatedTrickNumber = completedTrick.CompletedTrickNumber;
            IsDealCompleted = completedTrick.CompletedTrickNumber == MaximumMissionTrickCount;
            if (!IsDealCompleted && MissionAttempt.Status == MissionAttemptStatus.InProgress)
            {
                CurrentTrickNumber++;
            }
        }

        private void SetMissionAttempt(MissionAttemptState missionAttempt)
        {
            MissionAttempt = missionAttempt;
            CurrentObjectiveDraftSubmissionId = _identifierGenerator.GenerateGuid();
        }
    }
}
