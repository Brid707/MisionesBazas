using System;
using System.Reflection;

using Model.GameServices;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Session
{
    [TestFixture]
    public sealed class TestsClientSessions
    {
        private const string LoggerFactoryFieldName = "_loggerFactory";
        private const string SessionLoggerFieldName = "_sessionLogger";
        private const string ClientFieldName = "_client";
        private const string RequestClientFieldName = "_requestClient";
        private const string CurrentLobbyFieldName = "_currentLobby";

        private const string PrimaryLobbyCode = "SES12";
        private const string SecondaryLobbyCode = "OTH12";
        private const string SampleUsername = "pilot_one";
        private const string SampleEmail = "pilot@example.com";

        private const int RegisteredUserId = 101;
        private const int MinimumGuestUserId = -9999;
        private const int MaximumGuestUserId = -1000;
        private const int FirstStateVersion = 1;
        private const int SecondStateVersion = 2;
        private const int FifthStateVersion = 5;

        [SetUp]
        public void SetUp()
        {
            ResetAllSessions();
        }

        [TearDown]
        public void TearDown()
        {
            ResetAllSessions();
        }

        [Test]
        public void Current_UserSessionRepeatedAccess_ReturnsSameSingletonInstance()
        {
            UserSession firstReference = UserSession.Current;

            UserSession secondReference = UserSession.Current;

            Assert.That(secondReference, Is.SameAs(firstReference));
        }

        [Test]
        public void SetUser_ValidSessionData_MarksSessionAuthenticated()
        {
            UserSessionData userData = new UserSessionData
            {
                IdUser = RegisteredUserId,
                Username = SampleUsername,
                Email = SampleEmail
            };

            UserSession.Current.SetUser(userData);

            Assert.That(UserSession.Current.IsAuthenticated &&
                ReferenceEquals(UserSession.Current.CurrentUser, userData), Is.True);
        }

        [Test]
        public void ClearSession_AuthenticatedUser_ClearsCurrentUserAndMarksUnauthenticated()
        {
            UserSession.Current.SetUser(new UserSessionData { IdUser = RegisteredUserId });

            UserSession.Current.ClearSession();

            Assert.That(!UserSession.Current.IsAuthenticated && UserSession.Current.CurrentUser == null, Is.True);
        }

        [Test]
        public void EnsureActiveUserId_AuthenticatedUser_ReturnsExistingUserId()
        {
            UserSession.Current.SetUser(new UserSessionData { IdUser = RegisteredUserId });

            int activeUserId = UserSession.Current.EnsureActiveUserId();

            Assert.That(activeUserId, Is.EqualTo(RegisteredUserId));
        }

        [Test]
        public void EnsureActiveUserId_UnauthenticatedUser_CreatesReusableNegativeGuestIdInRange()
        {
            int firstGuestId = UserSession.Current.EnsureActiveUserId();

            int secondGuestId = UserSession.Current.EnsureActiveUserId();

            Assert.That(firstGuestId == secondGuestId &&
                firstGuestId >= MinimumGuestUserId && firstGuestId <= MaximumGuestUserId, Is.True);
        }

        [Test]
        public void Client_LobbySessionWithoutConfiguredLogging_ThrowsInvalidOperationException()
        {
            LobbySession session = LobbySession.Current;

            TestDelegate accessClient = () => { ILobbyClient ignored = session.Client; };

            Assert.That(accessClient, Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void SetLobby_InitialLobbySnapshot_ActivatesCurrentLobby()
        {
            Lobby initialLobby = new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = FirstStateVersion };

            LobbySession.Current.SetLobby(initialLobby);

            Assert.That(LobbySession.Current.HasActiveLobby &&
                ReferenceEquals(LobbySession.Current.CurrentLobby, initialLobby), Is.True);
        }

        [Test]
        public void SetLobby_NewerVersionSameRoom_ReplacesCurrentLobby()
        {
            LobbySession.Current.SetLobby(new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = FirstStateVersion });
            Lobby newerLobby = new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = SecondStateVersion };

            LobbySession.Current.SetLobby(newerLobby);

            Assert.That(LobbySession.Current.CurrentLobby, Is.SameAs(newerLobby));
        }

        [Test]
        public void SetLobby_StaleVersionSameRoom_IgnoresSnapshotAndLogsDebug()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedDebug = false;
            logger.When(log => log.Debug(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedDebug = true);
            ConfigureLobbySessionLogger(logger);
            Lobby currentLobby = new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = FifthStateVersion };
            LobbySession.Current.SetLobby(currentLobby);
            Lobby staleLobby = new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = SecondStateVersion };

            LobbySession.Current.SetLobby(staleLobby);

            Assert.That(ReferenceEquals(LobbySession.Current.CurrentLobby, currentLobby) && hasLoggedDebug, Is.True);
        }

        [Test]
        public void SetLobby_DifferentLobbyCodeWithLowerVersion_ReplacesCurrentLobby()
        {
            LobbySession.Current.SetLobby(new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = FifthStateVersion });
            Lobby differentLobby = new Lobby { LobbyCode = SecondaryLobbyCode, StateVersion = FirstStateVersion };

            LobbySession.Current.SetLobby(differentLobby);

            Assert.That(LobbySession.Current.CurrentLobby, Is.SameAs(differentLobby));
        }

        [Test]
        public void SetLobby_NullLobby_ClearsActiveLobby()
        {
            LobbySession.Current.SetLobby(new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = FirstStateVersion });

            LobbySession.Current.SetLobby(null);

            Assert.That(LobbySession.Current.HasActiveLobby, Is.False);
        }

        [Test]
        public void ClearLobby_ActiveClientAndLobby_DisposesClientClearsLobbyAndLogsInfo()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedInfo = false;
            logger.When(log => log.Information(Arg.Any<string>())).Do(_ => hasLoggedInfo = true);
            ConfigureLobbySessionLogger(logger);
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            bool hasDisposedClient = false;
            lobbyClient.When(client => client.Dispose()).Do(_ => hasDisposedClient = true);
            SetPrivateField(LobbySession.Current, ClientFieldName, lobbyClient);
            LobbySession.Current.SetLobby(new Lobby { LobbyCode = PrimaryLobbyCode, StateVersion = FirstStateVersion });

            LobbySession.Current.ClearLobby();

            Assert.That(!LobbySession.Current.HasActiveLobby && hasDisposedClient && hasLoggedInfo, Is.True);
        }

        [Test]
        public void Client_FriendshipSessionWithoutConfiguredLogging_ThrowsInvalidOperationException()
        {
            FriendshipSession session = FriendshipSession.Current;

            TestDelegate accessClient = () => { IFriendshipClient ignored = session.Client; };

            Assert.That(accessClient, Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void RequestClient_FriendshipSessionWithoutConfiguredLogging_ThrowsInvalidOperationException()
        {
            FriendshipSession session = FriendshipSession.Current;

            TestDelegate accessRequestClient = () => { IFriendsRequestClient ignored = session.RequestClient; };

            Assert.That(accessRequestClient, Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void NotifyFriendsListChanged_WithSubscriber_RaisesEvent()
        {
            bool hasRaisedEvent = false;
            EventHandler handler = (_, __) => hasRaisedEvent = true;
            FriendshipSession.Current.FriendsListChanged += handler;

            try
            {
                FriendshipSession.Current.NotifyFriendsListChanged();
            }
            finally
            {
                FriendshipSession.Current.FriendsListChanged -= handler;
            }

            Assert.That(hasRaisedEvent, Is.True);
        }

        [Test]
        public void ClearSession_ActiveSocialClients_DisposesBothClientsAndLogsInfo()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedInfo = false;
            logger.When(log => log.Information(Arg.Any<string>())).Do(_ => hasLoggedInfo = true);
            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();
            loggerFactory.CreateLogger<FriendshipSession>().Returns(logger);
            FriendshipSession.Current.ConfigureLogging(loggerFactory);
            IFriendshipClient friendshipClient = Substitute.For<IFriendshipClient>();
            IFriendsRequestClient requestClient = Substitute.For<IFriendsRequestClient>();
            bool hasDisposedFriendshipClient = false;
            bool hasDisposedRequestClient = false;
            friendshipClient.When(client => client.Dispose()).Do(_ => hasDisposedFriendshipClient = true);
            requestClient.When(client => client.Dispose()).Do(_ => hasDisposedRequestClient = true);
            SetPrivateField(FriendshipSession.Current, ClientFieldName, friendshipClient);
            SetPrivateField(FriendshipSession.Current, RequestClientFieldName, requestClient);

            FriendshipSession.Current.ClearSession();

            Assert.That(hasDisposedFriendshipClient && hasDisposedRequestClient && hasLoggedInfo, Is.True);
        }

        private static void ConfigureLobbySessionLogger(ILoggerService logger)
        {
            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();
            loggerFactory.CreateLogger<LobbySession>().Returns(logger);
            LobbySession.Current.ConfigureLogging(loggerFactory);
        }

        private static void ResetAllSessions()
        {
            UserSession.Current.ClearSession();
            SetPrivateField(LobbySession.Current, CurrentLobbyFieldName, null);
            SetPrivateField(LobbySession.Current, ClientFieldName, null);
            SetPrivateField(LobbySession.Current, LoggerFactoryFieldName, null);
            SetPrivateField(LobbySession.Current, SessionLoggerFieldName, null);
            SetPrivateField(FriendshipSession.Current, ClientFieldName, null);
            SetPrivateField(FriendshipSession.Current, RequestClientFieldName, null);
            SetPrivateField(FriendshipSession.Current, LoggerFactoryFieldName, null);
            SetPrivateField(FriendshipSession.Current, SessionLoggerFieldName, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(target, value);
        }
    }
}
