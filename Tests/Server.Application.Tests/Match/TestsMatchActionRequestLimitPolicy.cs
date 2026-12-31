using System.Collections.Generic;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;

namespace Server.Application.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchActionRequestLimitPolicy
    {
        private const int MaximumRequestsPerSecond = 2;
        private const int SingleRequest = 1;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const long WindowStartMilliseconds = 700;
        private const long MiddleWindowMilliseconds = 1200;
        private const long LastWindowMilliseconds = 1699;
        private const long NextWindowMilliseconds = 1700;

        private long _currentMilliseconds;
        private Dictionary<int, MatchActionRequestBudget> _budgetsByParticipant;
        private MatchActionRequestLimitPolicy _policy;

        [SetUp]
        public void SetUp()
        {
            _currentMilliseconds = WindowStartMilliseconds;
            _budgetsByParticipant = new Dictionary<int, MatchActionRequestBudget>();
            IMatchClock matchClock = Substitute.For<IMatchClock>();
            matchClock.GetTimestampMilliseconds().Returns(_ => _currentMilliseconds);
            _policy = new MatchActionRequestLimitPolicy(matchClock, MaximumRequestsPerSecond);
        }

        [Test]
        public void ConsumeWindow_FirstRequest_StartsWindowAtCurrentTime()
        {
            MatchActionRequestBudget previousBudget = null;

            MatchActionRequestBudget budget = _policy.ConsumeWindow(previousBudget);

            Assert.That(budget.WindowStartedMilliseconds, Is.EqualTo(WindowStartMilliseconds));
        }

        [Test]
        public void ConsumeWindow_LastAllowedRequest_AcceptsRequest()
        {
            MatchActionRequestBudget previousBudget = _policy.ConsumeWindow(null);

            MatchActionRequestBudget budget = _policy.ConsumeWindow(previousBudget);

            Assert.That(budget, Is.Not.Null);
        }

        [Test]
        public void ConsumeWindow_SpacedRequests_KeepsWindowStartOfFirstRequest()
        {
            MatchActionRequestBudget previousBudget = _policy.ConsumeWindow(null);
            _currentMilliseconds = MiddleWindowMilliseconds;

            MatchActionRequestBudget budget = _policy.ConsumeWindow(previousBudget);

            Assert.That(budget.WindowStartedMilliseconds, Is.EqualTo(WindowStartMilliseconds));
        }

        [Test]
        public void ConsumeParticipantWindow_LimitReachedAtWindowEnd_RejectsRequest()
        {
            ExhaustWindow(FirstUserId);
            _currentMilliseconds = LastWindowMilliseconds;

            MatchActionRequestBudget budget = _policy.ConsumeParticipantWindow(_budgetsByParticipant, FirstUserId);

            Assert.That(budget, Is.Null);
        }

        [Test]
        public void ConsumeParticipantWindow_NextWindow_RestartsRequestCount()
        {
            ExhaustWindow(FirstUserId);
            _currentMilliseconds = NextWindowMilliseconds;

            MatchActionRequestBudget budget = _policy.ConsumeParticipantWindow(_budgetsByParticipant, FirstUserId);

            Assert.That(budget.RequestsInWindow, Is.EqualTo(SingleRequest));
        }

        [Test]
        public void ConsumeParticipantWindow_OtherParticipantExhausted_AcceptsRequest()
        {
            ExhaustWindow(FirstUserId);

            MatchActionRequestBudget budget = _policy.ConsumeParticipantWindow(_budgetsByParticipant, SecondUserId);

            Assert.That(budget, Is.Not.Null);
        }

        private void ExhaustWindow(int participantUserId)
        {
            for (int requestIndex = 0; requestIndex < MaximumRequestsPerSecond; requestIndex++)
            {
                _policy.ConsumeParticipantWindow(_budgetsByParticipant, participantUserId);
            }
        }
    }
}
