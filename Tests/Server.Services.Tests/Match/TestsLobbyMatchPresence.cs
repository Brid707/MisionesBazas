using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Match
{
    [TestFixture]
    public sealed class TestsLobbyMatchPresence
    {
        private const string LobbyCode = "PRS41";
        private const int FirstUserId = 411;
        private const int SecondUserId = 412;
        private const int MissionAttemptId = 3;
        private const long VersionOffset = 1;

        private static readonly Guid MatchId = new Guid("8f6d2b1c-4a37-4e0b-9c55-7d1e3f2a6b90");
        private static readonly TimeSpan OriginalTimeout = TimeSpan.FromSeconds(45);
        private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(1);

        private static readonly Exception[] ProbeFailures = { new TimeoutException(), new CommunicationException() };

        private ILobbyCallback _firstCallback;
        private ILobbyCallback _secondCallback;
        private LobbyConnectionRegistry _registry;
        private LobbyMatchPresence _presence;

        [SetUp]
        public void SetUp()
        {
            _registry = new LobbyConnectionRegistry(Substitute.For<IMatchClock>());
            _firstCallback = RegisterResponsiveCallback(FirstUserId);
            _secondCallback = RegisterResponsiveCallback(SecondUserId);
            _presence = new LobbyMatchPresence(_registry, Substitute.For<ILoggerService>());
        }

        [Test]
        public void IsPresenceConfirmed_EveryParticipantResponds_ReturnsTrue()
        {
            MatchPresenceQuery query = CreateCurrentQuery();

            bool isConfirmed = _presence.IsPresenceConfirmed(query);

            Assert.That(isConfirmed, Is.True);
        }

        [Test]
        public void IsPresenceConfirmed_StaleConnectionVersion_ReturnsFalse()
        {
            MatchPresenceQuery currentQuery = CreateCurrentQuery();
            MatchPresenceQuery staleQuery = currentQuery with
            {
                ExpectedConnectionVersion = currentQuery.ExpectedConnectionVersion - VersionOffset
            };

            bool isConfirmed = _presence.IsPresenceConfirmed(staleQuery);

            Assert.That(isConfirmed, Is.False);
        }

        [Test]
        public void IsPresenceConfirmed_ParticipantDeniesPresence_ReturnsFalse()
        {
            _secondCallback.IsMatchParticipantConnected(MatchId, MissionAttemptId).Returns(false);

            bool isConfirmed = _presence.IsPresenceConfirmed(CreateCurrentQuery());

            Assert.That(isConfirmed, Is.False);
        }

        [Test]
        public void IsParticipantResponsive_ParticipantWithoutCallback_ReturnsFalse()
        {
            _registry.UnregisterCallback(LobbyCode, SecondUserId);

            bool isResponsive = _presence.IsParticipantResponsive(CreateCurrentQuery());

            Assert.That(isResponsive, Is.False);
        }

        [TestCaseSource(nameof(ProbeFailures))]
        public void IsParticipantResponsive_ProbeFails_ReportsParticipantMissing(Exception probeFailure)
        {
            _secondCallback.IsMatchParticipantConnected(MatchId, MissionAttemptId).Returns(_ => throw probeFailure);

            _presence.IsParticipantResponsive(CreateCurrentQuery());

            Assert.That(_presence.ReadPresence(CreateQuery()).MissingParticipantUserIds,
                Is.EqualTo(new[] { SecondUserId }));
        }

        [Test]
        public void IsParticipantResponsive_ProbeInProgress_LimitsChannelTimeout()
        {
            var channel = (IContextChannel)_firstCallback;
            TimeSpan timeoutDuringProbe = OriginalTimeout;
            _firstCallback.When(callback => callback.IsMatchParticipantConnected(MatchId, MissionAttemptId))
                .Do(_ => timeoutDuringProbe = channel.OperationTimeout);

            _presence.IsParticipantResponsive(CreateCurrentQuery());

            Assert.That(timeoutDuringProbe, Is.EqualTo(ProbeTimeout));
        }

        [Test]
        public void IsParticipantResponsive_ProbeCompleted_RestoresChannelTimeout()
        {
            var channel = (IContextChannel)_firstCallback;

            _presence.IsParticipantResponsive(CreateCurrentQuery());

            Assert.That(channel.OperationTimeout, Is.EqualTo(OriginalTimeout));
        }

        private ILobbyCallback RegisterResponsiveCallback(int participantUserId)
        {
            ILobbyCallback callback = LobbyCallbackChannel.Create(CommunicationState.Opened);
            ((IContextChannel)callback).OperationTimeout = OriginalTimeout;
            callback.IsMatchParticipantConnected(MatchId, MissionAttemptId).Returns(true);
            _registry.RegisterCallback(LobbyCode, participantUserId, callback);

            return callback;
        }

        private MatchPresenceQuery CreateCurrentQuery()
        {
            MatchPresenceQuery query = CreateQuery();

            return query with { ExpectedConnectionVersion = _presence.ReadPresence(query).ConnectionVersion };
        }

        private static MatchPresenceQuery CreateQuery()
        {
            return new MatchPresenceQuery
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                ParticipantUserIds = new[] { FirstUserId, SecondUserId }
            };
        }
    }
}
