using Model.Services;
using NUnit.Framework;
using LobbyContract = Model.GameServices.Lobby;
using LobbyFailureReasonContract = Model.GameServices.LobbyFailureReason;
using LobbyPlayerContract = Model.GameServices.LobbyPlayer;
using LobbyResultContract = Model.GameServices.LobbyResult;
using LobbyRoom = Model.Services.Lobby;
using LobbySettingsContract = Model.GameServices.LobbySettings;

namespace Client.Model.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyContractMapper
    {
        private const int HostUserId = 7;
        private const int GuestUserId = -15;
        private const string HostUsername = "captain_one";
        private const string GuestToken = "guest-token";
        private const string LobbyCode = "ABC123";
        private const byte PlayerLimit = 5;
        private const byte TargetMissionCount = 10;
        private const byte LobbyStatus = 2;
        private const long StateVersion = 12;
        private const LobbyFailureReasonContract UnknownFailureReason = (LobbyFailureReasonContract)int.MaxValue;

        [Test]
        public void MapLobby_MissingLobby_ReturnsNull()
        {
            LobbyRoom lobby = LobbyContractMapper.MapLobby(null);

            Assert.That(lobby, Is.Null);
        }

        [Test]
        public void MapLobby_ConfirmedLobby_PreservesData()
        {
            var contract = new LobbyContract
            {
                LobbyCode = LobbyCode,
                HostUserId = HostUserId,
                IsPrivate = true,
                IsChatSendingAvailable = false,
                PlayerLimit = PlayerLimit,
                TargetMissionCount = TargetMissionCount,
                Status = LobbyStatus,
                StateVersion = StateVersion
            };

            LobbyRoom lobby = LobbyContractMapper.MapLobby(contract);

            Assert.That(new object[] { lobby.LobbyCode, lobby.HostUserId, lobby.IsPrivate,
                lobby.IsChatSendingAvailable, lobby.PlayerLimit, lobby.TargetMissionCount, lobby.Status,
                lobby.StateVersion }, Is.EqualTo(new object[] { LobbyCode, HostUserId, true, false, PlayerLimit,
                TargetMissionCount, LobbyStatus, StateVersion }));
        }

        [Test]
        public void MapLobby_MissingPlayers_KeepsPlayersMissing()
        {
            LobbyRoom lobby = LobbyContractMapper.MapLobby(new LobbyContract());

            Assert.That(lobby.Players, Is.Null);
        }

        [Test]
        public void MapLobby_PlayersWithMissingEntry_KeepsOnlyPlayerData()
        {
            var contract = new LobbyContract { Players = new[] { null, CreateHost() } };

            LobbyRoom lobby = LobbyContractMapper.MapLobby(contract);

            Assert.That(lobby.Players, Has.One.Matches<LobbyPlayer>(IsExpectedHost));
        }

        [Test]
        public void MapLobbyPlayer_MissingPlayer_ReturnsNull()
        {
            LobbyPlayer player = LobbyContractMapper.MapLobbyPlayer(null);

            Assert.That(player, Is.Null);
        }

        [Test]
        public void MapLobbyResult_UnavailableService_ReturnsNull()
        {
            LobbyResult result = LobbyContractMapper.MapLobbyResult(null);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void MapLobbyResult_AcceptedRequest_PreservesData()
        {
            var contract = new LobbyResultContract
            {
                IsSuccess = true,
                Lobby = new LobbyContract { LobbyCode = LobbyCode },
                GuestUserId = GuestUserId,
                GuestSessionToken = GuestToken
            };

            LobbyResult result = LobbyContractMapper.MapLobbyResult(contract);

            Assert.That(new object[] { result.IsSuccess, result.Lobby.LobbyCode, result.GuestUserId,
                result.GuestSessionToken }, Is.EqualTo(new object[] { true, LobbyCode, GuestUserId, GuestToken }));
        }

        [Test]
        public void MapLobbyResult_EveryContractReason_PreservesReasonName(
            [Values] LobbyFailureReasonContract failureReason)
        {
            var contract = new LobbyResultContract { FailureReason = failureReason };

            LobbyResult result = LobbyContractMapper.MapLobbyResult(contract);

            Assert.That(result.FailureReason.ToString(), Is.EqualTo(failureReason.ToString()));
        }

        [Test]
        public void MapLobbyResult_UnknownContractReason_ReportsPersistenceFailure()
        {
            var contract = new LobbyResultContract { FailureReason = UnknownFailureReason };

            LobbyResult result = LobbyContractMapper.MapLobbyResult(contract);

            Assert.That(result.FailureReason, Is.EqualTo(LobbyFailureReason.PersistenceFailure));
        }

        [Test]
        public void MapToContract_SelectedSettings_PreservesData()
        {
            var settings = new LobbySettings
            {
                TargetMissionCount = TargetMissionCount,
                PlayerLimit = PlayerLimit,
                IsPrivate = true
            };

            LobbySettingsContract contract = LobbyContractMapper.MapToContract(settings);

            Assert.That(new object[] { contract.TargetMissionCount, contract.PlayerLimit, contract.IsPrivate },
                Is.EqualTo(new object[] { TargetMissionCount, PlayerLimit, true }));
        }

        private static LobbyPlayerContract CreateHost()
        {
            return new LobbyPlayerContract
            {
                IdUser = HostUserId,
                Username = HostUsername,
                IsHost = true,
                IsReady = false
            };
        }

        private static bool IsExpectedHost(LobbyPlayer player)
        {
            return player.IdUser == HostUserId && player.Username == HostUsername && player.IsHost && !player.IsReady;
        }
    }
}
