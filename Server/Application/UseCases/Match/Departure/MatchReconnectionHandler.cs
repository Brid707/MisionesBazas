using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;

namespace Application.UseCases
{
    /// <summary>Monitors match connectivity, applies silent micro-outage tolerance, and manages 60-second grace pauses.</summary>
    internal sealed class MatchReconnectionHandler
    {
        private const long MillisecondsPerSecond = 1000L;

        private readonly IMatchStateStore _matchStateStore;
        private readonly IMatchClock _matchClock;
        private readonly IMatchParticipantPresence _participantPresence;

        public MatchReconnectionHandler(IMatchStateStore matchStateStore, IMatchClock matchClock,
            IMatchParticipantPresence participantPresence)
        {
            _matchStateStore = matchStateStore ?? throw new ArgumentNullException(nameof(matchStateStore));
            _matchClock = matchClock ?? throw new ArgumentNullException(nameof(matchClock));
            _participantPresence = participantPresence ?? throw new ArgumentNullException(nameof(participantPresence));
        }

        public IReadOnlyList<MatchPresenceEvaluationResult> EvaluateActiveMatchPresences()
        {
            var matchPresenceEvaluations = new List<MatchPresenceEvaluationResult>();
            long nowMilliseconds = _matchClock.GetTimestampMilliseconds();

            foreach (KeyValuePair<string, MatchState> storedMatch in _matchStateStore.GetMatches())
            {
                MatchPresenceEvaluationResult matchPresenceEvaluation =
                    EvaluateSingleMatch(storedMatch, nowMilliseconds);
                if (HasActionableEvaluation(matchPresenceEvaluation))
                {
                    matchPresenceEvaluations.Add(matchPresenceEvaluation);
                }
            }

            return matchPresenceEvaluations;
        }

        public MatchReconnectionCommit MarkParticipantReconnected(string lobbyCode, int participantUserId)
        {
            var reconnectionCommit = new MatchReconnectionCommit();

            if (!string.IsNullOrWhiteSpace(lobbyCode))
            {
                MatchState matchState = _matchStateStore.FindMatch(lobbyCode);
                if (matchState != null)
                {
                    long nowMilliseconds = _matchClock.GetTimestampMilliseconds();
                    lock (matchState)
                    {
                        reconnectionCommit = ApplyParticipantReconnectedUnderLock(
                            matchState, participantUserId, nowMilliseconds);
                    }
                }
            }

            return reconnectionCommit;
        }

        internal static MatchReconnectionCommit ApplyParticipantReconnectedUnderLock(MatchState matchState,
            int participantUserId, long nowMilliseconds)
        {
            MatchReconnectionCommit reconnectionCommit = CreateReconnectionCommit(false, matchState.MatchStateVersion);
            int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);

            if (participantSeat >= 0 && !matchState.DepartureState.HasDeparted(participantUserId))
            {
                bool wasParticipantInGrace = matchState.ReconnectionState.MarkReconnected(
                    participantUserId, nowMilliseconds);
                if (wasParticipantInGrace)
                {
                    ResumePhaseOrBumpVersionUnderLock(matchState);
                    reconnectionCommit = CreateReconnectionCommit(true, matchState.MatchStateVersion);
                }
            }

            return reconnectionCommit;
        }

        private MatchPresenceEvaluationResult EvaluateSingleMatch(KeyValuePair<string, MatchState> storedMatch,
            long nowMilliseconds)
        {
            MatchPresenceEvaluationResult matchPresenceEvaluation = null;
            string lobbyCode = storedMatch.Key;
            MatchState matchState = storedMatch.Value;
            MatchPresenceQuery fullPresenceQuery = BuildFullPresenceQueryIfMonitored(lobbyCode, matchState);

            if (fullPresenceQuery != null)
            {
                matchPresenceEvaluation = EvaluateMonitoredMatch(lobbyCode, matchState, fullPresenceQuery);
            }

            return matchPresenceEvaluation;
        }

        private MatchPresenceEvaluationResult EvaluateMonitoredMatch(string lobbyCode, MatchState matchState,
            MatchPresenceQuery fullPresenceQuery)
        {
            MatchPresenceEvaluationResult matchPresenceEvaluation = null;
            long nowMilliseconds = _matchClock.GetTimestampMilliseconds();
            MatchParticipantPresence participantPresence = _participantPresence.ReadPresence(fullPresenceQuery);
            MatchPresenceScanSummary scanSummary = ScanMatchPresenceUnderLock(
                matchState, participantPresence, nowMilliseconds);

            if (scanSummary.IsMonitorable)
            {
                if (ProbeMissingCandidates(lobbyCode, matchState, scanSummary.ProbeCandidateUserIds))
                {
                    scanSummary.HasStateChanged = true;
                    scanSummary.CommittedMatchStateVersion = ReadMatchStateVersionUnderLock(matchState);
                }

                matchPresenceEvaluation = new MatchPresenceEvaluationResult
                {
                    LobbyCode = lobbyCode,
                    HasStateChanged = scanSummary.HasStateChanged,
                    CommittedMatchStateVersion = scanSummary.CommittedMatchStateVersion,
                    ExpiredParticipantUserIds = scanSummary.ExpiredParticipantUserIds
                };
            }

            return matchPresenceEvaluation;
        }

        private static MatchPresenceQuery BuildFullPresenceQueryIfMonitored(string lobbyCode, MatchState matchState)
        {
            MatchPresenceQuery presenceQuery = null;

            lock (matchState)
            {
                if (CanMonitorMatch(matchState))
                {
                    presenceQuery = CreatePresenceQuery(lobbyCode, matchState, 0);
                }
            }

            return presenceQuery;
        }

        private static MatchPresenceScanSummary ScanMatchPresenceUnderLock(MatchState matchState,
            MatchParticipantPresence participantPresence, long nowMilliseconds)
        {
            var scanSummary = new MatchPresenceScanSummary();

            lock (matchState)
            {
                if (CanMonitorMatch(matchState))
                {
                    scanSummary = UpdatePresenceUnderLock(matchState, participantPresence, nowMilliseconds);
                    scanSummary.IsMonitorable = true;
                    scanSummary.ExpiredParticipantUserIds =
                        matchState.ReconnectionState.GetExpiredParticipantUserIds(nowMilliseconds);
                    scanSummary.CommittedMatchStateVersion = matchState.MatchStateVersion;
                }
            }

            return scanSummary;
        }

        private static long ReadMatchStateVersionUnderLock(MatchState matchState)
        {
            lock (matchState)
            {
                return matchState.MatchStateVersion;
            }
        }

        private bool ProbeMissingCandidates(string lobbyCode, MatchState matchState,
            List<int> probeCandidateUserIds)
        {
            bool hasStateChanged = false;

            foreach (int candidateUserId in probeCandidateUserIds)
            {
                if (ProbeSingleCandidate(lobbyCode, matchState, candidateUserId))
                {
                    hasStateChanged = true;
                }
            }

            return hasStateChanged;
        }

        private bool ProbeSingleCandidate(string lobbyCode, MatchState matchState, int candidateUserId)
        {
            bool hasStateChanged = false;
            MatchPresenceQuery singleParticipantQuery = BuildProbeQueryIfEligible(
                lobbyCode, matchState, candidateUserId);

            if (singleParticipantQuery != null)
            {
                bool isParticipantResponsive = _participantPresence.IsParticipantResponsive(singleParticipantQuery);
                lock (matchState)
                {
                    hasStateChanged = ApplyProbeOutcomeUnderLock(
                        matchState, candidateUserId, isParticipantResponsive);
                }
            }

            return hasStateChanged;
        }

        private static MatchPresenceQuery BuildProbeQueryIfEligible(string lobbyCode, MatchState matchState,
            int candidateUserId)
        {
            MatchPresenceQuery probeQuery = null;

            lock (matchState)
            {
                bool isEligible = CanMonitorMatch(matchState) &&
                    !matchState.DepartureState.HasDeparted(candidateUserId) &&
                    !matchState.ReconnectionState.HasGracePeriod(candidateUserId);
                if (isEligible)
                {
                    probeQuery = CreatePresenceQuery(lobbyCode, matchState, candidateUserId);
                }
            }

            return probeQuery;
        }

        private bool ApplyProbeOutcomeUnderLock(MatchState matchState, int candidateUserId,
            bool isParticipantResponsive)
        {
            bool hasStateChanged = false;

            if (CanMonitorMatch(matchState) && !matchState.DepartureState.HasDeparted(candidateUserId))
            {
                long nowMilliseconds = _matchClock.GetTimestampMilliseconds();
                if (isParticipantResponsive)
                {
                    hasStateChanged = ApplyParticipantReconnectedUnderLock(
                        matchState, candidateUserId, nowMilliseconds).HasStateChanged;
                }
                else if (HasSilentToleranceElapsed(matchState, candidateUserId, nowMilliseconds))
                {
                    long graceDeadlineMilliseconds = nowMilliseconds +
                        DisconnectionPolicyRules.ReconnectionGracePeriodSeconds * MillisecondsPerSecond;
                    hasStateChanged = StartGracePeriodUnderLock(
                        matchState, candidateUserId, graceDeadlineMilliseconds);
                }
            }

            return hasStateChanged;
        }

        private static MatchPresenceScanSummary UpdatePresenceUnderLock(MatchState matchState,
            MatchParticipantPresence participantPresence, long nowMilliseconds)
        {
            var scanSummary = new MatchPresenceScanSummary();
            var missingParticipantSet = new HashSet<int>(
                participantPresence.MissingParticipantUserIds ?? Array.Empty<int>());
            var checkContext = new ParticipantPresenceCheckContext
            {
                NowMilliseconds = nowMilliseconds,
                ScanSummary = scanSummary
            };

            foreach (int participantUserId in matchState.ParticipantUserIds)
            {
                if (!matchState.DepartureState.HasDeparted(participantUserId))
                {
                    checkContext.IsMissing = missingParticipantSet.Contains(participantUserId);
                    ProcessActiveParticipantPresenceUnderLock(matchState, participantUserId, checkContext);
                }
            }

            return scanSummary;
        }

        private static void ProcessActiveParticipantPresenceUnderLock(MatchState matchState, int participantUserId,
            ParticipantPresenceCheckContext checkContext)
        {
            if (!checkContext.IsMissing)
            {
                MatchReconnectionCommit participantReconnectionCommit = ApplyParticipantReconnectedUnderLock(
                    matchState, participantUserId, checkContext.NowMilliseconds);
                if (participantReconnectionCommit.HasStateChanged)
                {
                    checkContext.ScanSummary.HasStateChanged = true;
                }
            }
            else if (ShouldProbeMissingParticipant(matchState, participantUserId, checkContext.NowMilliseconds))
            {
                checkContext.ScanSummary.ProbeCandidateUserIds.Add(participantUserId);
            }
        }

        private static bool ShouldProbeMissingParticipant(MatchState matchState, int participantUserId,
            long nowMilliseconds)
        {
            bool shouldProbe = false;

            if (!matchState.ReconnectionState.HasGracePeriod(participantUserId))
            {
                if (!matchState.ReconnectionState.TryGetLastSeen(participantUserId, out _))
                {
                    matchState.ReconnectionState.MarkSeen(participantUserId, nowMilliseconds);
                }
                else
                {
                    shouldProbe = HasSilentToleranceElapsed(matchState, participantUserId, nowMilliseconds);
                }
            }

            return shouldProbe;
        }

        private static bool HasSilentToleranceElapsed(MatchState matchState, int participantUserId,
            long nowMilliseconds)
        {
            long silentToleranceMilliseconds = MissionTransitionPolicy.PresenceLeaseSeconds * MillisecondsPerSecond;
            return matchState.ReconnectionState.TryGetLastSeen(participantUserId, out long lastSeenMilliseconds) &&
                nowMilliseconds - lastSeenMilliseconds >= silentToleranceMilliseconds;
        }

        private static void ResumePhaseOrBumpVersionUnderLock(MatchState matchState)
        {
            bool shouldRestorePreviousPhase = !matchState.ReconnectionState.IsPauseActive &&
                !matchState.DepartureState.IsVotingActive &&
                matchState.MissionAttempt != null &&
                matchState.MissionAttempt.Phase == MissionAttemptPhase.PausedByDisconnection;

            if (shouldRestorePreviousPhase)
            {
                matchState.CommitMissionAttemptUpdate(matchState.MissionAttempt with
                {
                    Phase = matchState.ReconnectionState.PhaseBeforePause
                });
            }
            else
            {
                matchState.MatchStateVersion++;
            }
        }

        private static bool StartGracePeriodUnderLock(MatchState matchState, int participantUserId,
            long graceDeadlineMilliseconds)
        {
            bool hasGracePeriodStarted = false;

            if (matchState.MissionAttempt != null &&
                matchState.ReconnectionState.BeginGracePeriod(
                    participantUserId, graceDeadlineMilliseconds, matchState.MissionAttempt.Phase))
            {
                ApplyGracePeriodPhaseUpdateUnderLock(matchState);
                hasGracePeriodStarted = true;
            }

            return hasGracePeriodStarted;
        }

        private static void ApplyGracePeriodPhaseUpdateUnderLock(MatchState matchState)
        {
            if (matchState.MissionAttempt.Phase != MissionAttemptPhase.PausedByDisconnection)
            {
                matchState.CommitMissionAttemptUpdate(matchState.MissionAttempt with
                {
                    Phase = MissionAttemptPhase.PausedByDisconnection
                });
            }
            else
            {
                matchState.MatchStateVersion++;
            }
        }

        private static bool HasActionableEvaluation(MatchPresenceEvaluationResult matchPresenceEvaluation)
        {
            return matchPresenceEvaluation != null &&
                (matchPresenceEvaluation.HasStateChanged ||
                    matchPresenceEvaluation.ExpiredParticipantUserIds.Length > 0);
        }

        private static bool CanMonitorMatch(MatchState matchState)
        {
            return matchState.MissionAttempt != null && !MatchDepartureHandler.IsMatchTerminated(matchState);
        }

        private static MatchReconnectionCommit CreateReconnectionCommit(bool hasStateChanged,
            long committedMatchStateVersion)
        {
            return new MatchReconnectionCommit
            {
                HasStateChanged = hasStateChanged,
                CommittedMatchStateVersion = committedMatchStateVersion
            };
        }

        private static MatchPresenceQuery CreatePresenceQuery(string lobbyCode, MatchState matchState,
            int singleParticipantUserId)
        {
            int[] participantUserIds;
            if (singleParticipantUserId != 0)
            {
                participantUserIds = new[] { singleParticipantUserId };
            }
            else
            {
                participantUserIds = matchState.ParticipantUserIds
                    .Where(userId => !matchState.DepartureState.HasDeparted(userId))
                    .ToArray();
            }

            return new MatchPresenceQuery
            {
                LobbyCode = lobbyCode,
                MatchId = matchState.MatchId,
                MissionAttemptId = matchState.MissionAttempt?.MissionAttemptId ?? 0,
                ParticipantUserIds = participantUserIds
            };
        }
    }
}
