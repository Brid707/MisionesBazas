using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;

namespace Application.UseCases
{
    /// <summary>
    /// Monitors match connectivity, applies silent micro-outage tolerance, and manages 60-second grace pauses.
    /// </summary>
    internal sealed class MatchReconnectionHandler
    {
        private const long MillisecondsPerSecond = 1000L;
        private const int AllParticipantsScopeUserId = 0;

        private readonly IMatchStateStore _matchStateStore;
        private readonly IMatchClock _matchClock;
        private readonly IMatchParticipantPresence _participantPresence;

        public MatchReconnectionHandler(IMatchStateStore matchStateStore, IMatchClock matchClock,
            IMatchParticipantPresence participantPresence)
        {
            _matchStateStore = matchStateStore;
            _matchClock = matchClock;
            _participantPresence = participantPresence;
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
                        reconnectionCommit = ApplyParticipantReconnectedUnderLock(matchState, participantUserId,
                            nowMilliseconds);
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
                bool hasParticipantBeenInGrace = matchState.ReconnectionState.HasGracePeriod(participantUserId);
                matchState.ReconnectionState.MarkReconnected(participantUserId, nowMilliseconds);
                if (hasParticipantBeenInGrace)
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
            MatchPresenceScanSummary scanSummary = ScanMatchPresenceUnderLock(matchState, participantPresence,
                nowMilliseconds);

            if (scanSummary.IsMonitorable)
            {
                MatchReconnectionCommit probeCommit = ProbeMissingCandidates(lobbyCode, matchState,
                    scanSummary.ProbeCandidateUserIds);
                if (probeCommit.HasStateChanged)
                {
                    scanSummary.HasStateChanged = true;
                    scanSummary.CommittedMatchStateVersion = probeCommit.CommittedMatchStateVersion;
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
                    presenceQuery = CreatePresenceQuery(lobbyCode, matchState, AllParticipantsScopeUserId);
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

        private MatchReconnectionCommit ProbeMissingCandidates(string lobbyCode, MatchState matchState,
            List<int> probeCandidateUserIds)
        {
            bool hasStateChanged = false;

            foreach (int candidateUserId in probeCandidateUserIds)
            {
                if (ProbeSingleCandidate(lobbyCode, matchState, candidateUserId).HasStateChanged)
                {
                    hasStateChanged = true;
                }
            }

            return CreateReconnectionCommit(hasStateChanged, ReadMatchStateVersionUnderLock(matchState));
        }

        private MatchReconnectionCommit ProbeSingleCandidate(string lobbyCode, MatchState matchState,
            int candidateUserId)
        {
            var probeCommit = new MatchReconnectionCommit();
            MatchPresenceQuery singleParticipantQuery = BuildProbeQueryIfEligible(lobbyCode, matchState,
                candidateUserId);

            if (singleParticipantQuery != null)
            {
                bool isParticipantResponsive = _participantPresence.IsParticipantResponsive(singleParticipantQuery);
                lock (matchState)
                {
                    probeCommit = ApplyProbeOutcomeUnderLock(matchState, candidateUserId, isParticipantResponsive);
                }
            }

            return probeCommit;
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

        private MatchReconnectionCommit ApplyProbeOutcomeUnderLock(MatchState matchState, int candidateUserId,
            bool isParticipantResponsive)
        {
            MatchReconnectionCommit probeCommit = CreateReconnectionCommit(false, matchState.MatchStateVersion);

            if (CanMonitorMatch(matchState) && !matchState.DepartureState.HasDeparted(candidateUserId))
            {
                long nowMilliseconds = _matchClock.GetTimestampMilliseconds();
                if (isParticipantResponsive)
                {
                    probeCommit = ApplyParticipantReconnectedUnderLock(matchState, candidateUserId, nowMilliseconds);
                }
                else if (HasSilentToleranceElapsed(matchState, candidateUserId, nowMilliseconds))
                {
                    long graceDeadlineMilliseconds = nowMilliseconds +
                        DisconnectionPolicy.ReconnectionGracePeriodSeconds * MillisecondsPerSecond;
                    probeCommit = StartGracePeriodUnderLock(matchState, candidateUserId, graceDeadlineMilliseconds);
                }
            }

            return probeCommit;
        }

        private static MatchPresenceScanSummary UpdatePresenceUnderLock(MatchState matchState,
            MatchParticipantPresence participantPresence, long nowMilliseconds)
        {
            var scanSummary = new MatchPresenceScanSummary();
            var missingParticipantUserIds = new HashSet<int>(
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
                    checkContext.IsMissing = missingParticipantUserIds.Contains(participantUserId);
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
                MatchReconnectionCommit participantReconnectionCommit = ApplyParticipantReconnectedUnderLock(matchState,
                    participantUserId, checkContext.NowMilliseconds);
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
                if (!matchState.ReconnectionState.GetLastSeenMilliseconds(participantUserId).HasValue)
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
            long? lastSeenMilliseconds = matchState.ReconnectionState.GetLastSeenMilliseconds(participantUserId);
            return lastSeenMilliseconds.HasValue &&
                nowMilliseconds - lastSeenMilliseconds.Value >= silentToleranceMilliseconds;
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
                matchState.AdvanceStateVersion();
            }
        }

        private static MatchReconnectionCommit StartGracePeriodUnderLock(MatchState matchState, int participantUserId,
            long graceDeadlineMilliseconds)
        {
            MatchReconnectionCommit gracePeriodCommit = CreateReconnectionCommit(false, matchState.MatchStateVersion);

            if (matchState.MissionAttempt != null &&
                !matchState.ReconnectionState.HasGracePeriod(participantUserId))
            {
                matchState.ReconnectionState.BeginGracePeriod(participantUserId, graceDeadlineMilliseconds,
                    matchState.MissionAttempt.Phase);
                ApplyGracePeriodPhaseUpdateUnderLock(matchState);
                gracePeriodCommit = CreateReconnectionCommit(true, matchState.MatchStateVersion);
            }

            return gracePeriodCommit;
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
                matchState.AdvanceStateVersion();
            }
        }

        private static bool HasActionableEvaluation(MatchPresenceEvaluationResult matchPresenceEvaluation)
        {
            return matchPresenceEvaluation != null && (matchPresenceEvaluation.HasStateChanged ||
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
            if (singleParticipantUserId != AllParticipantsScopeUserId)
            {
                participantUserIds = new[] { singleParticipantUserId };
            }
            else
            {
                participantUserIds = matchState.ParticipantUserIds.Where(userId
                    => !matchState.DepartureState.HasDeparted(userId)).ToArray();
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
