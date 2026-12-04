using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.ServiceModel;

using Application.Models;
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
        private const string LobbyCodePrefix = "PRS";
        private const string WhitespaceLobbyCode = "   ";
        private const string PaddedLowercaseCode = "  prs11  ";
        private const string NormalizedCode = "PRS11";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string RoomCallbacksFieldName = "_roomCallbacks";
        private const string LeasesFieldName = "Leases";
        private const string ForgetRoomMethodName = "ForgetRoom";
        private const string TryGetValueMethodName = "TryGetValue";
        private const string LastSeenTimestampPropertyName = "LastSeenTimestamp";
        private const string ProbeTimeoutMessage = "Presence probe timed out";
        private const string ProbeCommunicationMessage = "Presence probe channel faulted";
        private const string TimeoutRestoreErrorMessage = "Cannot restore timeout";

        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int MissionAttemptId = 1;
        private const int ZeroCount = 0;
        private const int SingleCallbackCount = 1;
        private const int OriginalTimeoutSeconds = 30;
        private const int ExpiredLeaseExtraSeconds = 2;
        private const int LeaseOutputArgumentIndex = 1;
        private const long MismatchedConnectionVersion = 999999L;

        private readonly List<string> _usedLobbyCodes = new List<string>();
        private static int _lobbyCounter;

        [TearDown]
        public void TearDown()
        {
            MethodInfo forgetMethod = typeof(LobbyMatchPresence).GetMethod(ForgetRoomMethodName,
                BindingFlags.Static | BindingFlags.NonPublic);
            foreach (string lobbyCode in _usedLobbyCodes)
            {
                forgetMethod.Invoke(null, new object[] { lobbyCode });
            }
            _usedLobbyCodes.Clear();
        }

        [Test]
        public void GetRoomCallbacks_WhitespaceLobbyCode_ReturnsEmptyArray()
        {
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();

            KeyValuePair<int, ILobbyCallback>[] callbacks = registry.GetRoomCallbacks(WhitespaceLobbyCode);

            Assert.That(callbacks.Length, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void GetRoomCallbacks_UnknownLobbyCode_ReturnsEmptyArray()
        {
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();

            KeyValuePair<int, ILobbyCallback>[] callbacks = registry.GetRoomCallbacks(UnknownLobbyCode);

            Assert.That(callbacks.Length, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void GetRoomCallbacks_PaddedLowercaseCode_FindsNormalizedRegisteredRoom()
        {
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, NormalizedCode, FirstUserId, CommunicationState.Opened);

            KeyValuePair<int, ILobbyCallback>[] callbacks = registry.GetRoomCallbacks(PaddedLowercaseCode);

            Assert.That(callbacks.Length == SingleCallbackCount && callbacks[ZeroCount].Key == FirstUserId, Is.True);
        }

        [Test]
        public void ReadPresence_AllParticipantsOpenedWithFreshLease_ReportsNoMissingParticipants()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            RegisterCallback(registry, lobbyCode, SecondUserId, CommunicationState.Opened);
            MatchPresenceQuery query = CreateQuery(lobbyCode, new[] { FirstUserId, SecondUserId });
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());

            MatchParticipantPresence result = presence.ReadPresence(query);

            Assert.That(result.MissingParticipantUserIds.Length, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void ReadPresence_UnregisteredParticipant_IncludesParticipantInMissingList()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            MatchPresenceQuery query = CreateQuery(lobbyCode, new[] { FirstUserId, SecondUserId });
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());

            MatchParticipantPresence result = presence.ReadPresence(query);

            Assert.That(result.MissingParticipantUserIds.SequenceEqual(new[] { SecondUserId }), Is.True);
        }

        [Test]
        public void ReadPresence_FaultedParticipantChannel_IncludesParticipantInMissingList()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            RegisterCallback(registry, lobbyCode, SecondUserId, CommunicationState.Faulted);
            MatchPresenceQuery query = CreateQuery(lobbyCode, new[] { FirstUserId, SecondUserId });
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());

            MatchParticipantPresence result = presence.ReadPresence(query);

            Assert.That(result.MissingParticipantUserIds.SequenceEqual(new[] { SecondUserId }), Is.True);
        }

        [Test]
        public void ReadPresence_ExpiredParticipantLease_MarksMissingAndAdvancesConnectionVersion()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback firstCallback = RegisterCallback(registry, lobbyCode, FirstUserId,
                CommunicationState.Opened);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());
            MatchPresenceQuery query = CreateQuery(lobbyCode, new[] { FirstUserId });
            MatchParticipantPresence initialPresence = presence.ReadPresence(query);
            ExpireCallbackLease(firstCallback);

            MatchParticipantPresence expiredPresence = presence.ReadPresence(query);

            Assert.That(expiredPresence.MissingParticipantUserIds.SequenceEqual(new[] { FirstUserId }) &&
                expiredPresence.ConnectionVersion > initialPresence.ConnectionVersion, Is.True);
        }

        [Test]
        public void IsParticipantResponsive_CallbackRespondsTrue_ReturnsTrueAndRestoresOperationTimeout()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            TimeSpan originalTimeout = TimeSpan.FromSeconds(OriginalTimeoutSeconds);
            ((IContextChannel)callback).OperationTimeout = originalTimeout;
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId).Returns(true);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());

            bool isResponsive = presence.IsParticipantResponsive(CreateQuery(lobbyCode, new[] { FirstUserId }));

            Assert.That(isResponsive && ((IContextChannel)callback).OperationTimeout == originalTimeout, Is.True);
        }

        [Test]
        public void IsParticipantResponsive_CallbackRespondsFalse_ReturnsFalseAndMarksUnavailable()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId).Returns(false);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());
            MatchPresenceQuery query = CreateQuery(lobbyCode, new[] { FirstUserId });

            bool isResponsive = presence.IsParticipantResponsive(query);

            Assert.That(!isResponsive &&
                presence.ReadPresence(query).MissingParticipantUserIds.SequenceEqual(new[] { FirstUserId }), Is.True);
        }

        [Test]
        public void IsParticipantResponsive_CallbackThrowsTimeoutException_ReturnsFalseAndLogsWarning()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId)
                .Returns(_ => throw new TimeoutException(ProbeTimeoutMessage));
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedWarning = false;
            logger.When(log => log.Warning(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedWarning = true);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, logger);

            bool isResponsive = presence.IsParticipantResponsive(CreateQuery(lobbyCode, new[] { FirstUserId }));

            Assert.That(!isResponsive && hasLoggedWarning, Is.True);
        }

        [Test]
        public void IsParticipantResponsive_CallbackThrowsCommunicationException_ReturnsFalseAndLogsWarning()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId)
                .Returns(_ => throw new CommunicationException(ProbeCommunicationMessage));
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedWarning = false;
            logger.When(log => log.Warning(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedWarning = true);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, logger);

            bool isResponsive = presence.IsParticipantResponsive(CreateQuery(lobbyCode, new[] { FirstUserId }));

            Assert.That(!isResponsive && hasLoggedWarning, Is.True);
        }

        [Test]
        public void IsParticipantResponsive_TimeoutRestoreThrowsInvalidOperation_LogsWarningAndReturnsResult()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId).Returns(true);
            TimeSpan originalTimeout = TimeSpan.FromSeconds(OriginalTimeoutSeconds);
            IContextChannel channel = (IContextChannel)callback;
            channel.OperationTimeout.Returns(originalTimeout);
            channel.When(target => target.OperationTimeout = originalTimeout)
                .Do(_ => throw new InvalidOperationException(TimeoutRestoreErrorMessage));
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedWarning = false;
            logger.When(log => log.Warning(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedWarning = true);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, logger);

            bool isResponsive = presence.IsParticipantResponsive(CreateQuery(lobbyCode, new[] { FirstUserId }));

            Assert.That(isResponsive && hasLoggedWarning, Is.True);
        }

        [Test]
        public void IsParticipantResponsive_MissingParticipantCallback_ReturnsFalse()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());

            bool isResponsive = presence.IsParticipantResponsive(CreateQuery(lobbyCode, new[] { FirstUserId }));

            Assert.That(isResponsive, Is.False);
        }

        [Test]
        public void IsPresenceConfirmed_ResponsiveWithMatchingConnectionVersion_ReturnsTrue()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId).Returns(true);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());
            MatchPresenceQuery baseQuery = CreateQuery(lobbyCode, new[] { FirstUserId });
            MatchParticipantPresence currentPresence = presence.ReadPresence(baseQuery);
            MatchPresenceQuery confirmQuery = baseQuery with
            {
                ExpectedConnectionVersion = currentPresence.ConnectionVersion
            };

            bool isConfirmed = presence.IsPresenceConfirmed(confirmQuery);

            Assert.That(isConfirmed, Is.True);
        }

        [Test]
        public void IsPresenceConfirmed_MismatchedConnectionVersion_ReturnsFalse()
        {
            string lobbyCode = AllocateLobbyCode();
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            ILobbyCallback callback = RegisterCallback(registry, lobbyCode, FirstUserId, CommunicationState.Opened);
            callback.IsMatchParticipantConnected(Arg.Any<Guid>(), MissionAttemptId).Returns(true);
            LobbyMatchPresence presence = new LobbyMatchPresence(registry, Substitute.For<ILoggerService>());
            MatchPresenceQuery confirmQuery = CreateQuery(lobbyCode, new[] { FirstUserId }) with
            {
                ExpectedConnectionVersion = MismatchedConnectionVersion
            };

            bool isConfirmed = presence.IsPresenceConfirmed(confirmQuery);

            Assert.That(isConfirmed, Is.False);
        }

        private string AllocateLobbyCode()
        {
            string lobbyCode = LobbyCodePrefix + (++_lobbyCounter);
            _usedLobbyCodes.Add(lobbyCode);
            return lobbyCode;
        }

        private static MatchPresenceQuery CreateQuery(string lobbyCode, int[] participantUserIds)
        {
            return new MatchPresenceQuery
            {
                LobbyCode = lobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = MissionAttemptId,
                ParticipantUserIds = participantUserIds
            };
        }

        private static ILobbyCallback RegisterCallback(LobbyCallbackRegistry registry, string lobbyCode,
            int participantUserId, CommunicationState channelState)
        {
            ILobbyCallback callback = Substitute.For<ILobbyCallback, IContextChannel>();
            ((IContextChannel)callback).State.Returns(channelState);
            FieldInfo roomsField = typeof(LobbyCallbackRegistry).GetField(RoomCallbacksFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>> rooms =
                (ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>>)roomsField.GetValue(registry);
            ConcurrentDictionary<int, ILobbyCallback> participants = rooms.GetOrAdd(lobbyCode,
                _ => new ConcurrentDictionary<int, ILobbyCallback>());
            participants[participantUserId] = callback;
            return callback;
        }

        private static void ExpireCallbackLease(ILobbyCallback callback)
        {
            FieldInfo leasesField = typeof(LobbyMatchPresence).GetField(LeasesFieldName,
                BindingFlags.Static | BindingFlags.NonPublic);
            object leasesTable = leasesField.GetValue(null);
            MethodInfo tryGetValue = leasesTable.GetType().GetMethod(TryGetValueMethodName);
            object[] arguments = new object[] { callback, null };
            tryGetValue.Invoke(leasesTable, arguments);
            object lease = arguments[LeaseOutputArgumentIndex];
            PropertyInfo lastSeenProperty = lease.GetType().GetProperty(LastSeenTimestampPropertyName);
            long expiredTimestamp = Stopwatch.GetTimestamp() -
                Stopwatch.Frequency * (MissionTransitionPolicy.PresenceLeaseSeconds + ExpiredLeaseExtraSeconds);
            lastSeenProperty.SetValue(lease, expiredTimestamp);
        }
    }
}
