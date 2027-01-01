using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Serializes match mutations and retains decisions within their attempt scope.</summary>
    public sealed class MatchUseCase : IMatchUseCase
    {
        // The registry is cleared on every mission attempt, which accepts at most 40 card plays (one per deck card).
        // The remaining margin absorbs rejected submissions; once exhausted, new ones are rejected without eviction.
        private const int MaximumProcessedSubmissionsPerMissionAttempt = 4096;
        private const string MatchIdentityConflictMessage = "MatchIdentityConflict";

        private const string MatchStartedTemplate =
            "Match {MatchId} started for lobby {LobbyCode} with {ParticipantCount} participants.";
        private const string MatchIdentityConflictTemplate =
            "Match identity conflict detected for lobby {LobbyCode} (Instance: {LobbyInstanceId}).";
        private const string MatchSubmissionCapacityReachedTemplate =
            "Match {MatchId} reached maximum submission capacity limit of {Limit}.";
        private const string MissionExperiencePersistenceFailedTemplate =
            "Failed to persist experience for match {MatchId}, mission {MissionNumber}.";

        private readonly IMatchStateStore _matchStateStore;
        private readonly ILoggerService _logger;
        private readonly IMatchClock _matchClock;
        private readonly IIdentifierGenerator _identifierGenerator;
        private readonly IMatchParticipantPresence _participantPresence;
        private readonly IExperienceRepository _experienceRepository;

        private readonly MissionAttemptPreparation _missionAttemptPreparation;
        private readonly MatchDistressSignalHandler _distressSignalHandler;
        private readonly MatchObjectiveDraftHandler _objectiveDraftHandler;
        private readonly MatchRadioCommunicationHandler _radioCommunicationHandler;
        private readonly MatchSpecialPreparationHandler _specialPreparationHandler;
        private readonly MatchMissionRetryHandler _missionRetryHandler;
        private readonly MatchTransitionSchedulingHandler _transitionSchedulingHandler;
        private readonly MatchTransitionExecutionHandler _transitionExecutionHandler;
        private readonly MatchDepartureHandler _departureHandler;
        private readonly MatchReconnectionHandler _reconnectionHandler;

        public MatchUseCase(IMatchStateStore matchStateStore, IMissionDeckDealer missionDeckDealer,
            MatchExecutionDependencyContext executionDependencies)
        {
            _matchStateStore = matchStateStore;
            _logger = executionDependencies.Logger;
            _matchClock = executionDependencies.MatchClock;
            _identifierGenerator = executionDependencies.IdentifierGenerator;
            _participantPresence = executionDependencies.ParticipantPresence;
            _experienceRepository = executionDependencies.ExperienceRepository;

            _missionAttemptPreparation = new MissionAttemptPreparation(missionDeckDealer, _identifierGenerator);
            _distressSignalHandler = new MatchDistressSignalHandler(_matchStateStore);
            _objectiveDraftHandler = new MatchObjectiveDraftHandler(_matchStateStore, _matchClock);
            _radioCommunicationHandler = new MatchRadioCommunicationHandler(_matchStateStore, _matchClock);
            _specialPreparationHandler = new MatchSpecialPreparationHandler(_matchStateStore, _matchClock);
            _missionRetryHandler = new MatchMissionRetryHandler(_matchStateStore);
            _transitionSchedulingHandler = new MatchTransitionSchedulingHandler(_matchStateStore, _matchClock,
                _participantPresence);
            _transitionExecutionHandler = new MatchTransitionExecutionHandler(
                new MatchTransitionExecutionDependencyContext
                {
                    MatchStateStore = _matchStateStore,
                    MatchClock = _matchClock,
                    ParticipantPresence = _participantPresence
                }, _missionAttemptPreparation, _logger);
            _departureHandler = new MatchDepartureHandler(_matchStateStore, _missionAttemptPreparation, _logger);
            _reconnectionHandler = new MatchReconnectionHandler(_matchStateStore, _matchClock, _participantPresence);
        }

        public Guid StartMatch(MatchStartContext startContext)
        {
            int[] participantUserIds = startContext.ParticipantUserIds;
            MatchState matchState = _matchStateStore.GetOrCreateMatch(startContext.LobbyCode,
                () => CreateMatchState(startContext));
            if (matchState.LobbyInstanceId != startContext.LobbyInstanceId ||
                matchState.TargetMissionCount != startContext.TargetMissionCount ||
                !matchState.ParticipantUserIds.SequenceEqual(participantUserIds))
            {
                _logger.Warning(MatchIdentityConflictTemplate, startContext.LobbyCode, startContext.LobbyInstanceId);
                throw new InvalidOperationException(MatchIdentityConflictMessage);
            }

            _logger.Information(MatchStartedTemplate, matchState.MatchId, startContext.LobbyCode,
                participantUserIds.Length);
            return matchState.MatchId;
        }

        public PlayerMatchSnapshot GetPlayerMatch(string lobbyCode, int participantUserId)
        {
            PlayerMatchSnapshot playerSnapshot = null;
            MatchState matchState = _matchStateStore.FindMatch(lobbyCode);
            if (matchState != null)
            {
                long nowMilliseconds = _matchClock.GetTimestampMilliseconds();
                lock (matchState)
                {
                    int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);
                    if (participantSeat >= 0 && !matchState.DepartureState.HasDeparted(participantUserId))
                    {
                        MatchReconnectionHandler.ApplyParticipantReconnectedUnderLock(matchState, participantUserId,
                            nowMilliseconds);
                        playerSnapshot = MatchSnapshotProjection.CreateSnapshot(matchState, participantSeat,
                            nowMilliseconds);
                    }
                }
            }
            return playerSnapshot;
        }

        public CardPlayDecision PlayCard(CardPlaySubmission cardPlaySubmission, int participantUserId)
        {
            PlayProcessingOutcome playOutcome = PlayProcessingOutcome.CreateFromDecision(new CardPlayDecision
            {
                CardPlaySubmissionId = cardPlaySubmission?.CardPlaySubmissionId ?? Guid.Empty,
                RejectionReason = MatchRejectionReason.MatchUnavailable
            });
            MatchState matchState = null;
            if (cardPlaySubmission != null && !string.IsNullOrWhiteSpace(cardPlaySubmission.LobbyCode))
            {
                matchState = _matchStateStore.FindMatch(cardPlaySubmission.LobbyCode);
                if (matchState != null)
                {
                    lock (matchState)
                    {
                        playOutcome = ProcessPlayUnderLock(matchState, cardPlaySubmission, participantUserId);
                    }
                }
            }
            if (playOutcome.PendingExperienceGrant != null)
            {
                PersistMissionExperienceSafely(matchState, playOutcome.PendingExperienceGrant);
            }
            return playOutcome.Decision;
        }

        public DistressSignalCommit SubmitDistressSignal(DistressSignalRequest request, int participantUserId)
        {
            return _distressSignalHandler.SubmitDistressSignal(request, participantUserId);
        }

        public ObjectiveDraftDecision ProcessObjectiveDraftAction(ObjectiveDraftSubmission submission,
            int participantUserId)
        {
            return _objectiveDraftHandler.ProcessObjectiveDraftAction(submission, participantUserId);
        }

        public RadioCommunicationCommit SubmitRadioCommunication(RadioCommunicationRequest request,
            int participantUserId)
        {
            return _radioCommunicationHandler.SubmitRadioCommunication(request, participantUserId);
        }

        public MissionPreparationCommit ProcessMissionPreparation(MissionPreparationRequest request,
            int participantUserId)
        {
            return _specialPreparationHandler.ProcessMissionPreparation(request, participantUserId);
        }

        public MissionRetryConfirmation ConfirmMissionRetry(MissionRetryRequest missionRetryRequest,
            int participantUserId)
        {
            return _missionRetryHandler.ConfirmMissionRetry(missionRetryRequest, participantUserId);
        }

        public IReadOnlyList<MissionTransitionWork> TakeDueMissionTransitions(int maximumPreparations)
        {
            return _transitionSchedulingHandler.TakeDueMissionTransitions(maximumPreparations);
        }

        public MissionTransitionExecutionResult ReleaseMissionTransitionReservation(
            MissionTransitionWork transitionWork, bool hasPreparationFailed)
        {
            return _transitionExecutionHandler.ReleaseMissionTransitionReservation(transitionWork,
                hasPreparationFailed);
        }

        public MissionTransitionExecutionResult ExecuteScheduledMissionTransition(MissionTransitionWork transitionWork,
            CancellationToken cancellationToken)
        {
            return _transitionExecutionHandler.ExecuteScheduledMissionTransition(transitionWork, cancellationToken);
        }

        public MatchDepartureOutcome LeaveMatch(string lobbyCode, int participantUserId)
        {
            return _departureHandler.LeaveMatch(lobbyCode, participantUserId);
        }

        public DepartureResolutionCommit SubmitDepartureResolutionVote(DepartureResolutionRequest request,
            int participantUserId)
        {
            return _departureHandler.SubmitDepartureResolutionVote(request, participantUserId);
        }

        public IReadOnlyList<MatchPresenceEvaluationResult> EvaluateActiveMatchPresences()
        {
            return _reconnectionHandler.EvaluateActiveMatchPresences();
        }

        public MatchReconnectionCommit MarkParticipantReconnected(string lobbyCode, int participantUserId)
        {
            return _reconnectionHandler.MarkParticipantReconnected(lobbyCode, participantUserId);
        }

        internal static MissionRoleAssignmentContext CreateRoleContext(MatchState matchState, int actorSeat,
            int targetSeat)
        {
            return MatchSpecialPreparationHandler.CreateRoleContext(matchState, actorSeat, targetSeat);
        }

        internal static int CountCapturedHearts(MatchState matchState)
        {
            return MatchFinalMissionPreparationHandler.CountCapturedHearts(matchState);
        }

        private MatchState CreateMatchState(MatchStartContext startContext)
        {
            var matchState = new MatchState(startContext, _identifierGenerator);
            PreparedMissionAttempt preparedAttempt = _missionAttemptPreparation.Prepare(
                new MissionAttemptPreparationContext
                {
                    MissionNumber = MissionCatalog.MinimumMissionNumber,
                    MissionAttemptId = MissionAttemptPreparation.InitialMissionAttemptId,
                    AttemptNumber = Domain.MissionProgressionPolicy.InitialAttemptNumber,
                    ParticipantUserIds = matchState.ParticipantUserIds
                });
            matchState.InitializePreparedMissionAttempt(preparedAttempt);
            return matchState;
        }

        private PlayProcessingOutcome ProcessPlayUnderLock(MatchState matchState, CardPlaySubmission cardPlaySubmission,
            int participantUserId)
        {
            int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);
            var playDecision = new CardPlayDecision
            {
                CardPlaySubmissionId = cardPlaySubmission.CardPlaySubmissionId,
                CommittedMatchStateVersion = matchState.MatchStateVersion
            };
            PlayProcessingOutcome playOutcome = null;
            if (participantSeat < 0)
            {
                playDecision.RejectionReason = MatchRejectionReason.ParticipantNotAllowed;
            }
            else if (cardPlaySubmission.MatchId != matchState.MatchId ||
                cardPlaySubmission.CardPlaySubmissionId == Guid.Empty)
            {
                playDecision.RejectionReason = MatchRejectionReason.InvalidSubmission;
            }
            else if (cardPlaySubmission.MissionAttemptId != matchState.MissionAttempt.MissionAttemptId)
            {
                playDecision.RejectionReason = MatchRejectionReason.WrongMissionAttempt;
            }
            else
            {
                playOutcome = ProcessIdentifiedPlay(matchState, cardPlaySubmission, participantSeat);
            }
            return playOutcome ?? PlayProcessingOutcome.CreateFromDecision(playDecision);
        }

        private PlayProcessingOutcome ProcessIdentifiedPlay(MatchState matchState,
            CardPlaySubmission cardPlaySubmission, int participantSeat)
        {
            PlayProcessingOutcome playOutcome;
            if (matchState.ProcessedCardPlayDecisionsBySubmissionId.TryGetValue(cardPlaySubmission.CardPlaySubmissionId,
                out ProcessedCardPlay processedPlay))
            {
                playOutcome = PlayProcessingOutcome.CreateFromDecision(ResolveRepeatedPlay(processedPlay,
                    cardPlaySubmission, matchState.ParticipantUserIds[participantSeat]));
            }
            else
            {
                playOutcome = ProcessNewPlay(matchState, cardPlaySubmission, participantSeat);
            }
            return playOutcome;
        }

        private static CardPlayDecision ResolveRepeatedPlay(ProcessedCardPlay processedPlay,
            CardPlaySubmission cardPlaySubmission, int participantUserId)
        {
            bool isSameSubmission = processedPlay.ParticipantUserId == participantUserId &&
                processedPlay.CardId == cardPlaySubmission.CardId &&
                processedPlay.ExpectedMatchStateVersion == cardPlaySubmission.ExpectedMatchStateVersion &&
                processedPlay.MissionAttemptId == cardPlaySubmission.MissionAttemptId;
            return isSameSubmission ? MatchSnapshotProjection.CloneDecision(processedPlay.Decision) :
                new CardPlayDecision
                {
                    CardPlaySubmissionId = cardPlaySubmission.CardPlaySubmissionId,
                    RejectionReason = MatchRejectionReason.SubmissionIdentityReused
                };
        }

        private PlayProcessingOutcome ProcessNewPlay(MatchState matchState, CardPlaySubmission cardPlaySubmission,
            int participantSeat)
        {
            var playDecision = new CardPlayDecision { CardPlaySubmissionId = cardPlaySubmission.CardPlaySubmissionId };
            MissionExperienceGrantRequest pendingExperienceGrant = null;
            if (matchState.ProcessedCardPlayDecisionsBySubmissionId.Count >=
                MaximumProcessedSubmissionsPerMissionAttempt)
            {
                _logger.Warning(MatchSubmissionCapacityReachedTemplate, matchState.MatchId,
                    MaximumProcessedSubmissionsPerMissionAttempt);
                playDecision.RejectionReason = MatchRejectionReason.SubmissionCapacityReached;
            }
            else
            {
                playDecision.RejectionReason = MatchPlayValidation.GetRejection(matchState, cardPlaySubmission,
                    participantSeat);
                if (playDecision.RejectionReason == MatchRejectionReason.None)
                {
                    pendingExperienceGrant = ApplyAcceptedPlay(matchState, cardPlaySubmission.CardId, participantSeat);
                    playDecision.IsAccepted = true;
                }
                playDecision.CommittedMatchStateVersion = matchState.MatchStateVersion;
                matchState.ProcessedCardPlayDecisionsBySubmissionId.Add(cardPlaySubmission.CardPlaySubmissionId,
                    new ProcessedCardPlay
                    {
                        ParticipantUserId = matchState.ParticipantUserIds[participantSeat],
                        CardId = cardPlaySubmission.CardId,
                        MissionAttemptId = cardPlaySubmission.MissionAttemptId,
                        ExpectedMatchStateVersion = cardPlaySubmission.ExpectedMatchStateVersion,
                        Decision = MatchSnapshotProjection.CloneDecision(playDecision)
                    });
            }
            return PlayProcessingOutcome.CreateEvaluated(playDecision, pendingExperienceGrant);
        }

        private static MissionExperienceGrantRequest ApplyAcceptedPlay(MatchState matchState, int playedCardId,
            int participantSeat)
        {
            var acceptedPlay = new MatchCardPlay
            {
                PlayerUserId = matchState.ParticipantUserIds[participantSeat],
                CardId = playedCardId
            };
            MatchCardPlay[] candidateTrickPlays = matchState.CurrentTrickCardPlays.Concat(new[] { acceptedPlay })
                .ToArray();
            CompletedTrickResolution completedTrick = null;
            if (candidateTrickPlays.Length == matchState.ParticipantUserIds.Length)
            {
                completedTrick = MatchMissionEvaluationHandler.PrepareCompletedTrick(matchState, candidateTrickPlays);
            }
            MissionExperienceGrantRequest experienceGrant = null;
            if (completedTrick != null)
            {
                matchState.CommitCompletedTrickPlay(participantSeat, playedCardId, completedTrick);
                experienceGrant = TryCreateMissionExperienceGrant(matchState);
            }
            else
            {
                int nextTurnSeat = TrickTurnRuleSet.GetNextTurnSeat((byte)participantSeat,
                    matchState.ParticipantUserIds.Length);
                matchState.AdvanceTrickPlay(participantSeat, acceptedPlay, nextTurnSeat);
            }
            return experienceGrant;
        }

        private static MissionExperienceGrantRequest TryCreateMissionExperienceGrant(MatchState matchState)
        {
            MissionExperienceGrantRequest grantRequest = null;
            if (matchState.MissionAttempt.Status == TrickTakingMissions.Rules.Enums.MissionAttemptStatus.Succeeded)
            {
                int missionNumber = matchState.MissionAttempt.MissionNumber;
                int attemptNumber = matchState.MissionAttempt.AttemptNumber;
                int earnedXp = MissionExperiencePolicy.CalculateMissionXp(missionNumber, attemptNumber);

                if (!matchState.HasRewardedMission(missionNumber))
                {
                    matchState.RecordMissionExperienceReward(missionNumber, earnedXp);
                    int[] eligibleUserIds = matchState.ParticipantUserIds
                        .Where(userId => userId > 0 && !matchState.DepartureState.HasDeparted(userId))
                        .Distinct()
                        .OrderBy(userId => userId)
                        .ToArray();

                    if (eligibleUserIds.Length > 0)
                    {
                        grantRequest = new MissionExperienceGrantRequest
                        {
                            MatchId = matchState.MatchId,
                            MissionNumber = missionNumber,
                            XpPerPlayer = earnedXp,
                            EligibleUserIds = eligibleUserIds
                        };
                    }
                }
            }
            return grantRequest;
        }

        private void PersistMissionExperienceSafely(MatchState matchState, MissionExperienceGrantRequest grantRequest)
        {
            if (_experienceRepository != null)
            {
                try
                {
                    _experienceRepository.GrantMissionExperience(grantRequest);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, MissionExperiencePersistenceFailedTemplate, grantRequest.MatchId,
                        grantRequest.MissionNumber);
                    lock (matchState)
                    {
                        matchState.RecordExperienceStorageIssue(grantRequest.MissionNumber);
                    }
                }
            }
        }
    }
}
