using System.Collections.Generic;
using Application.Ports;

namespace Application.Models
{
    /// <summary>Applies the same monotonic request window before service and application work.</summary>
    public sealed class MatchActionRequestLimitPolicy
    {
        private const int WindowMilliseconds = 1000;

        private readonly IMatchClock _matchClock;
        private readonly int _maximumRequestsPerSecond;

        public MatchActionRequestLimitPolicy(IMatchClock matchClock, int maximumRequestsPerSecond)
        {
            _matchClock = matchClock;
            _maximumRequestsPerSecond = maximumRequestsPerSecond;
        }

        public MatchActionRequestBudget ConsumeParticipantWindow(
            IDictionary<int, MatchActionRequestBudget> budgetsByParticipant, int participantUserId)
        {
            budgetsByParticipant.TryGetValue(participantUserId, out MatchActionRequestBudget previousBudget);
            MatchActionRequestBudget consumedBudget = ConsumeWindow(previousBudget);
            if (consumedBudget != null)
            {
                budgetsByParticipant[participantUserId] = consumedBudget;
            }

            return consumedBudget;
        }

        public MatchActionRequestBudget ConsumeWindow(MatchActionRequestBudget previousBudget)
        {
            MatchActionRequestBudget requestBudget = previousBudget;
            long requestMilliseconds = _matchClock.GetTimestampMilliseconds();
            if (requestBudget == null ||
                requestMilliseconds - requestBudget.WindowStartedMilliseconds >= WindowMilliseconds)
            {
                requestBudget = new MatchActionRequestBudget { WindowStartedMilliseconds = requestMilliseconds };
            }

            MatchActionRequestBudget consumedBudget = null;
            if (requestBudget.RequestsInWindow < _maximumRequestsPerSecond)
            {
                consumedBudget = requestBudget with { RequestsInWindow = requestBudget.RequestsInWindow + 1 };
            }

            return consumedBudget;
        }
    }
}
