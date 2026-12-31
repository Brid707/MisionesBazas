using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.Services;

namespace Server.Services.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyConnectionRegistry
    {
        private const string LobbyCode = "REG31";
        private const string PaddedLobbyCode = "  reg31 ";
        private const string OtherLobbyCode = "REG32";
        private const string SessionId = "session-registered";
        private const string OtherSessionId = "session-foreign";
        private const int FirstUserId = 301;
        private const int SecondUserId = 302;
        private const int ConcurrentParticipantCount = 4000;
        private const int VersionChangesPerParticipant = 2;
        private const long LastLeaseMilliseconds = 5999;
        private const long ExpiredLeaseMilliseconds = 6000;
        private const long RenewedLeaseMilliseconds = 11999;

        private long _currentMilliseconds;
        private LobbyConnectionRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _currentMilliseconds = 0;
            IMatchClock matchClock = Substitute.For<IMatchClock>();
            matchClock.GetTimestampMilliseconds().Returns(_ => _currentMilliseconds);
            _registry = new LobbyConnectionRegistry(matchClock);
        }

        [Test]
        public void GetRoomCallbacks_PaddedLowercaseCode_ReturnsRegisteredCallback()
        {
            ILobbyCallback callback = RegisterOpenCallback(FirstUserId);

            KeyValuePair<int, ILobbyCallback>[] callbacks = _registry.GetRoomCallbacks(PaddedLobbyCode);

            Assert.That(callbacks.Single().Value, Is.SameAs(callback));
        }

        [Test]
        public void GetRoomCallbacks_UnknownRoom_ReturnsEmpty()
        {
            RegisterOpenCallback(FirstUserId);

            KeyValuePair<int, ILobbyCallback>[] callbacks = _registry.GetRoomCallbacks(OtherLobbyCode);

            Assert.That(callbacks, Is.Empty);
        }

        [Test]
        public void GetRoomCodes_TwoRooms_ReturnsBothCodes()
        {
            _registry.RegisterCallback(LobbyCode, FirstUserId, CreateOpenCallback());
            _registry.RegisterCallback(OtherLobbyCode, SecondUserId, CreateOpenCallback());

            string[] roomCodes = _registry.GetRoomCodes();

            Assert.That(roomCodes, Is.EquivalentTo(new[] { LobbyCode, OtherLobbyCode }));
        }

        [Test]
        public void RegisterCallback_NewChannel_ChangesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;

            RegisterOpenCallback(FirstUserId);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.GreaterThan(previousVersion));
        }

        [Test]
        public void RegisterCallback_SameChannel_PreservesConnectionVersion()
        {
            ILobbyCallback callback = RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;

            _registry.RegisterCallback(LobbyCode, FirstUserId, callback);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.EqualTo(previousVersion));
        }

        [Test]
        public void RegisterCallback_ConcurrentEntriesAndDepartures_CountsEveryVersionChange()
        {
            Parallel.For(0, ConcurrentParticipantCount, EnterAndLeaveRoom);

            long connectionVersion = ReadPresence(FirstUserId).ConnectionVersion;

            Assert.That(connectionVersion, Is.EqualTo(ConcurrentParticipantCount * VersionChangesPerParticipant));
        }

        [Test]
        public void RegisterCallback_AfterForgettingRoom_ContinuesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;
            _registry.ForgetRoom(LobbyCode);

            RegisterOpenCallback(FirstUserId);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.GreaterThan(previousVersion));
        }

        [Test]
        public void RegisterCallback_OtherRegistry_RemainsIsolated()
        {
            var otherRegistry = new LobbyConnectionRegistry(Substitute.For<IMatchClock>());

            otherRegistry.RegisterCallback(LobbyCode, FirstUserId, CreateOpenCallback());

            Assert.That(_registry.GetRoomCallbacks(LobbyCode), Is.Empty);
        }

        [Test]
        public void UnregisterCallback_RegisteredParticipant_ChangesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;

            _registry.UnregisterCallback(PaddedLobbyCode, FirstUserId);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.GreaterThan(previousVersion));
        }

        [Test]
        public void UnregisterCallback_UnknownParticipant_PreservesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;

            _registry.UnregisterCallback(LobbyCode, SecondUserId);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.EqualTo(previousVersion));
        }

        [Test]
        public void HasRemovedDisconnectedCallback_CurrentCallback_RemovesParticipant()
        {
            RegisterOpenCallback(FirstUserId);
            KeyValuePair<int, ILobbyCallback> participant = _registry.GetRoomCallbacks(LobbyCode).Single();

            _registry.HasRemovedDisconnectedCallback(LobbyCode, participant);

            Assert.That(_registry.GetRoomCallbacks(LobbyCode), Is.Empty);
        }

        [Test]
        public void HasRemovedDisconnectedCallback_CurrentCallback_ChangesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            KeyValuePair<int, ILobbyCallback> participant = _registry.GetRoomCallbacks(LobbyCode).Single();
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;

            _registry.HasRemovedDisconnectedCallback(LobbyCode, participant);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.GreaterThan(previousVersion));
        }

        [Test]
        public void HasRemovedDisconnectedCallback_ReplacedCallback_KeepsNewCallback()
        {
            RegisterOpenCallback(FirstUserId);
            KeyValuePair<int, ILobbyCallback> previousParticipant = _registry.GetRoomCallbacks(LobbyCode).Single();
            ILobbyCallback newCallback = RegisterOpenCallback(FirstUserId);

            _registry.HasRemovedDisconnectedCallback(LobbyCode, previousParticipant);

            Assert.That(_registry.GetRoomCallbacks(LobbyCode).Single().Value, Is.SameAs(newCallback));
        }

        [Test]
        public void ForgetRoom_RegisteredRoom_RemovesRoomCode()
        {
            RegisterOpenCallback(FirstUserId);

            _registry.ForgetRoom(PaddedLobbyCode);

            Assert.That(_registry.GetRoomCodes(), Is.Empty);
        }

        [Test]
        public void ForgetRoom_RegisteredRoom_RemovesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);

            _registry.ForgetRoom(PaddedLobbyCode);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.Zero);
        }

        [Test]
        public void ReadPresence_BeforeLeaseExpires_ReportsNoMissingParticipants()
        {
            RegisterOpenCallback(FirstUserId);
            _currentMilliseconds = LastLeaseMilliseconds;

            MatchParticipantPresence presence = ReadPresence(FirstUserId);

            Assert.That(presence.MissingParticipantUserIds, Is.Empty);
        }

        [Test]
        public void ReadPresence_ExpiredLease_ReportsMissingParticipant()
        {
            RegisterOpenCallback(FirstUserId);
            _currentMilliseconds = ExpiredLeaseMilliseconds;

            MatchParticipantPresence presence = ReadPresence(FirstUserId);

            Assert.That(presence.MissingParticipantUserIds, Is.EqualTo(new[] { FirstUserId }));
        }

        [Test]
        public void ReadPresence_ExpiredLease_ChangesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;
            _currentMilliseconds = ExpiredLeaseMilliseconds;

            MatchParticipantPresence presence = ReadPresence(FirstUserId);

            Assert.That(presence.ConnectionVersion, Is.GreaterThan(previousVersion));
        }

        [Test]
        public void ReadPresence_LeaseAlreadyExpired_ChangesConnectionVersionOnce()
        {
            RegisterOpenCallback(FirstUserId);
            _currentMilliseconds = ExpiredLeaseMilliseconds;
            long expiredVersion = ReadPresence(FirstUserId).ConnectionVersion;

            long repeatedVersion = ReadPresence(FirstUserId).ConnectionVersion;

            Assert.That(repeatedVersion, Is.EqualTo(expiredVersion));
        }

        [TestCase(CommunicationState.Closed)]
        [TestCase(CommunicationState.Faulted)]
        public void ReadPresence_ChannelNotOpened_ReportsMissingParticipant(CommunicationState channelState)
        {
            _registry.RegisterCallback(LobbyCode, FirstUserId, LobbyCallbackChannel.Create(channelState));

            MatchParticipantPresence presence = ReadPresence(FirstUserId, SecondUserId);

            Assert.That(presence.MissingParticipantUserIds, Is.EqualTo(new[] { FirstUserId, SecondUserId }));
        }

        [TestCase(SessionId, 0)]
        [TestCase(OtherSessionId, 1)]
        public void RenewPresence_RequestSession_RenewsOnlyRegisteredChannel(string requestSessionId,
            int expectedMissingCount)
        {
            RegisterOpenCallback(FirstUserId);
            _currentMilliseconds = LastLeaseMilliseconds;
            _registry.RenewPresence(LobbyCode, FirstUserId, requestSessionId);
            _currentMilliseconds = ExpiredLeaseMilliseconds;

            MatchParticipantPresence presence = ReadPresence(FirstUserId);

            Assert.That(presence.MissingParticipantUserIds, Has.Length.EqualTo(expectedMissingCount));
        }

        [Test]
        public void RenewPresence_ExpiredLease_ChangesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            _currentMilliseconds = ExpiredLeaseMilliseconds;
            long expiredVersion = ReadPresence(FirstUserId).ConnectionVersion;

            _registry.RenewPresence(LobbyCode, FirstUserId, SessionId);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.GreaterThan(expiredVersion));
        }

        [Test]
        public void RecordProbeResult_SuccessfulProbe_RestartsLease()
        {
            RegisterOpenCallback(FirstUserId);
            _currentMilliseconds = ExpiredLeaseMilliseconds;
            RecordProbeResult(hasResponse: true);
            _currentMilliseconds = RenewedLeaseMilliseconds;

            MatchParticipantPresence presence = ReadPresence(FirstUserId);

            Assert.That(presence.MissingParticipantUserIds, Is.Empty);
        }

        [Test]
        public void RecordProbeResult_FailedProbe_ReportsMissingParticipant()
        {
            RegisterOpenCallback(FirstUserId);

            RecordProbeResult(hasResponse: false);

            Assert.That(ReadPresence(FirstUserId).MissingParticipantUserIds, Is.EqualTo(new[] { FirstUserId }));
        }

        [Test]
        public void RecordProbeResult_FailedProbe_ChangesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            long previousVersion = ReadPresence(FirstUserId).ConnectionVersion;

            RecordProbeResult(hasResponse: false);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.GreaterThan(previousVersion));
        }

        [Test]
        public void RecordProbeResult_FailedProbeOfReplacedCallback_PreservesConnectionVersion()
        {
            RegisterOpenCallback(FirstUserId);
            KeyValuePair<int, ILobbyCallback> previousParticipant = _registry.GetRoomCallbacks(LobbyCode).Single();
            RegisterOpenCallback(FirstUserId);
            long currentVersion = ReadPresence(FirstUserId).ConnectionVersion;

            _registry.RecordProbeResult(LobbyCode, previousParticipant, hasResponse: false);

            Assert.That(ReadPresence(FirstUserId).ConnectionVersion, Is.EqualTo(currentVersion));
        }

        private void EnterAndLeaveRoom(int participantUserId)
        {
            _registry.RegisterCallback(LobbyCode, participantUserId, Substitute.For<ILobbyCallback>());
            _registry.UnregisterCallback(LobbyCode, participantUserId);
        }

        private void RecordProbeResult(bool hasResponse)
        {
            KeyValuePair<int, ILobbyCallback> participant = _registry.GetRoomCallbacks(LobbyCode).Single();
            _registry.RecordProbeResult(LobbyCode, participant, hasResponse);
        }

        private ILobbyCallback RegisterOpenCallback(int participantUserId)
        {
            ILobbyCallback callback = CreateOpenCallback();
            _registry.RegisterCallback(LobbyCode, participantUserId, callback);

            return callback;
        }

        private static ILobbyCallback CreateOpenCallback()
        {
            return LobbyCallbackChannel.Create(CommunicationState.Opened, SessionId);
        }

        private MatchParticipantPresence ReadPresence(params int[] participantUserIds)
        {
            return _registry.ReadPresence(new MatchPresenceQuery
            {
                LobbyCode = LobbyCode,
                ParticipantUserIds = participantUserIds
            });
        }
    }
}
