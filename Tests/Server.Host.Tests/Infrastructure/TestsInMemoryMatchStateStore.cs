using System;
using System.Collections.Generic;
using Application.Models;
using Application.Ports;
using Infrastructure.Gameplay;
using NSubstitute;
using NUnit.Framework;

namespace Server.Host.Tests.Infrastructure
{
    [TestFixture]
    public sealed class TestsInMemoryMatchStateStore
    {
        private const string PrimaryLobbyCode = "STR10";
        private const string LowercaseLobbyCode = "str10";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string WhitespaceLobbyCode = "   ";
        private const string LobbyCodePrefix = "LBY";
        private const string OverflowLobbyCode = "OVRFLW";
        private const string MatchCapacityReachedMessage = "MatchCapacityReached";

        private const int MaximumRetainedMatches = 128;
        private const int ZeroIndex = 0;
        private const int SingleInvocationCount = 1;
        private const int TwoMatchesCount = 2;

        private int _factoryCallCount;

        [Test]
        public void GetOrCreateMatch_NewLobbyCode_CreatesAndReturnsMatchState()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            MatchState createdMatch = CreateMatch();

            MatchState storedMatch = store.GetOrCreateMatch(PrimaryLobbyCode, () => createdMatch);

            Assert.That(storedMatch, Is.SameAs(createdMatch));
        }

        [Test]
        public void GetOrCreateMatch_ExistingLobbyCodeDifferentCasing_ReusesMatchWithoutInvokingFactory()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            _factoryCallCount = ZeroIndex;
            MatchState initialMatch = store.GetOrCreateMatch(PrimaryLobbyCode, CreateTrackedMatch);

            MatchState reusedMatch = store.GetOrCreateMatch(LowercaseLobbyCode, CreateTrackedMatch);

            Assert.That(ReferenceEquals(initialMatch, reusedMatch) && _factoryCallCount == SingleInvocationCount,
                Is.True);
        }

        [Test]
        public void GetOrCreateMatch_AtMaximumCapacity_ThrowsInvalidOperationException()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            FillStoreToCapacity(store);

            TestDelegate createBeyondCapacity = () => store.GetOrCreateMatch(OverflowLobbyCode, CreateMatch);

            Assert.That(createBeyondCapacity,
                Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(MatchCapacityReachedMessage));
        }

        [Test]
        public void GetOrCreateMatch_AfterRemovingMatchAtCapacity_AllowsNewMatch()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            FillStoreToCapacity(store);
            store.HasRemovedMatch(LobbyCodePrefix + ZeroIndex);
            MatchState replacementMatch = CreateMatch();

            MatchState storedMatch = store.GetOrCreateMatch(OverflowLobbyCode, () => replacementMatch);

            Assert.That(storedMatch, Is.SameAs(replacementMatch));
        }

        [Test]
        public void FindMatch_UnknownLobbyCode_ReturnsNull()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();

            MatchState foundMatch = store.FindMatch(UnknownLobbyCode);

            Assert.That(foundMatch, Is.Null);
        }

        [Test]
        public void FindMatch_ExistingLobbyCodeDifferentCasing_ReturnsStoredMatch()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            MatchState expectedMatch = store.GetOrCreateMatch(PrimaryLobbyCode, CreateMatch);

            MatchState foundMatch = store.FindMatch(LowercaseLobbyCode);

            Assert.That(foundMatch, Is.SameAs(expectedMatch));
        }

        [Test]
        public void GetMatches_MultipleStoredMatches_ReturnsDetachedSnapshot()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            store.GetOrCreateMatch(PrimaryLobbyCode, CreateMatch);
            store.GetOrCreateMatch(OverflowLobbyCode, CreateMatch);

            IReadOnlyList<KeyValuePair<string, MatchState>> storedMatches = store.GetMatches();

            Assert.That(storedMatches.Count, Is.EqualTo(TwoMatchesCount));
        }

        [Test]
        public void HasRemovedMatch_NullOrWhitespaceLobbyCode_ReturnsFalse()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            store.GetOrCreateMatch(PrimaryLobbyCode, CreateMatch);

            bool isRemoved = store.HasRemovedMatch(WhitespaceLobbyCode);

            Assert.That(isRemoved, Is.False);
        }

        [Test]
        public void HasRemovedMatch_UnknownLobbyCode_ReturnsFalse()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();

            bool isRemoved = store.HasRemovedMatch(UnknownLobbyCode);

            Assert.That(isRemoved, Is.False);
        }

        [Test]
        public void HasRemovedMatch_ExistingLobbyCodeDifferentCasing_RemovesMatchAndReturnsTrue()
        {
            InMemoryMatchStateStore store = new InMemoryMatchStateStore();
            store.GetOrCreateMatch(PrimaryLobbyCode, CreateMatch);

            bool isRemoved = store.HasRemovedMatch(LowercaseLobbyCode);

            Assert.That(isRemoved && store.FindMatch(PrimaryLobbyCode) == null, Is.True);
        }

        private MatchState CreateTrackedMatch()
        {
            _factoryCallCount++;
            return CreateMatch();
        }

        private static MatchState CreateMatch()
        {
            return new MatchState(new MatchStartContext(), Substitute.For<IIdentifierGenerator>());
        }

        private static void FillStoreToCapacity(InMemoryMatchStateStore store)
        {
            for (int matchIndex = ZeroIndex; matchIndex < MaximumRetainedMatches; matchIndex++)
            {
                store.GetOrCreateMatch(LobbyCodePrefix + matchIndex, CreateMatch);
            }
        }
    }
}
