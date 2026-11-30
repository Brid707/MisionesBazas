using System;
using System.Collections.Generic;
using System.Linq;
using Domain;

namespace Application.Models
{
    /// <summary>Tracks server-only reconnection grace deadlines while a match pauses for disconnected players.</summary>
    public sealed class MatchReconnectionState
    {
        private readonly Dictionary<int, long> _lastSeenMillisecondsByUserId = new Dictionary<int, long>();
        private readonly Dictionary<int, long> _graceDeadlineMillisecondsByUserId = new Dictionary<int, long>();

        public bool IsPauseActive { get; private set; }

        public MissionAttemptPhase PhaseBeforePause { get; private set; } = MissionAttemptPhase.RoleAndPreparation;

        public IReadOnlyCollection<int> DisconnectedUserIds => _graceDeadlineMillisecondsByUserId.Keys;

        public bool HasGracePeriod(int participantUserId)
        {
            return _graceDeadlineMillisecondsByUserId.ContainsKey(participantUserId);
        }

        public void MarkSeen(int participantUserId, long timestampMilliseconds)
        {
            _lastSeenMillisecondsByUserId[participantUserId] = timestampMilliseconds;
        }

        public bool TryGetLastSeen(int participantUserId, out long lastSeenMilliseconds)
        {
            return _lastSeenMillisecondsByUserId.TryGetValue(participantUserId, out lastSeenMilliseconds);
        }

        public bool BeginGracePeriod(int participantUserId, long deadlineMilliseconds, MissionAttemptPhase currentPhase)
        {
            bool hasGracePeriodStarted = false;

            if (!_graceDeadlineMillisecondsByUserId.ContainsKey(participantUserId))
            {
                if (!IsPauseActive && currentPhase != MissionAttemptPhase.PausedByDisconnection)
                {
                    PhaseBeforePause = currentPhase;
                }

                IsPauseActive = true;
                _graceDeadlineMillisecondsByUserId[participantUserId] = deadlineMilliseconds;
                hasGracePeriodStarted = true;
            }

            return hasGracePeriodStarted;
        }

        public bool MarkReconnected(int participantUserId, long timestampMilliseconds)
        {
            _lastSeenMillisecondsByUserId[participantUserId] = timestampMilliseconds;
            bool hasParticipantBeenInGrace = _graceDeadlineMillisecondsByUserId.Remove(participantUserId);
            if (hasParticipantBeenInGrace && _graceDeadlineMillisecondsByUserId.Count == 0)
            {
                IsPauseActive = false;
            }

            return hasParticipantBeenInGrace;
        }

        public bool RemoveParticipant(int participantUserId)
        {
            _lastSeenMillisecondsByUserId.Remove(participantUserId);
            bool hasGracePeriodBeenRemoved = _graceDeadlineMillisecondsByUserId.Remove(participantUserId);
            if (_graceDeadlineMillisecondsByUserId.Count == 0)
            {
                IsPauseActive = false;
            }

            return hasGracePeriodBeenRemoved;
        }

        public int[] GetExpiredParticipantUserIds(long currentTimestampMilliseconds)
        {
            return _graceDeadlineMillisecondsByUserId
                .Where(entry => currentTimestampMilliseconds >= entry.Value)
                .Select(entry => entry.Key)
                .ToArray();
        }

        public int[] GetOrderedDisconnectedUserIds()
        {
            return _graceDeadlineMillisecondsByUserId.Keys
                .OrderBy(userId => userId)
                .ToArray();
        }

        public int GetRemainingGraceSeconds(long currentTimestampMilliseconds)
        {
            int remainingSeconds = 0;

            if (_graceDeadlineMillisecondsByUserId.Count > 0)
            {
                long earliestDeadline = _graceDeadlineMillisecondsByUserId.Values.Min();
                long remainingMilliseconds = Math.Max(0L, earliestDeadline - currentTimestampMilliseconds);
                int computedSeconds = (int)Math.Ceiling(remainingMilliseconds / 1000.0);
                remainingSeconds = Math.Min(DisconnectionPolicyRules.ReconnectionGracePeriodSeconds, computedSeconds);
            }

            return remainingSeconds;
        }

        public void Clear()
        {
            IsPauseActive = false;
            PhaseBeforePause = MissionAttemptPhase.RoleAndPreparation;
            _lastSeenMillisecondsByUserId.Clear();
            _graceDeadlineMillisecondsByUserId.Clear();
        }
    }
}
