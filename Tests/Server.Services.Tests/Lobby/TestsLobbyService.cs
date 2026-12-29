using System.ServiceModel;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Security;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyService
    {
        private const int ForgedGuestUserId = -4321;
        private const int AssignedGuestUserId = -15;
        private const int AccountUserId = 51;
        private const int RejectionErrorCode = 103;
        private const string LobbyCode = "GST22";
        private const string GuestToken = "guest-token";
        private const string RejectionMessage = "rejected";
        private const string ParticipantNotAllowedFault = "ParticipantNotAllowed";

        private ILobbyUseCase _lobbyUseCase;
        private LobbyService _service;

        [SetUp]
        public void SetUp()
        {
            LobbyActionOutcome rejection = LobbyActionOutcome.CreateFailed(RejectionErrorCode, RejectionMessage);
            _lobbyUseCase = Substitute.For<ILobbyUseCase>();
            _lobbyUseCase.JoinLobby(Arg.Any<string>(), Arg.Any<int>()).Returns(rejection);
            _lobbyUseCase.CreateLobby(Arg.Any<int>(), Arg.Any<LobbyConfiguration>()).Returns(rejection);
            IAccountAccessPolicy accountAccessPolicy = Substitute.For<IAccountAccessPolicy>();
            accountAccessPolicy.IsAccountOperationAllowed(AccountUserId, Arg.Any<string>()).Returns(true);
            IGuestParticipantCredentialRegistry credentialRegistry =
                Substitute.For<IGuestParticipantCredentialRegistry>();
            credentialRegistry.ResolveOrIssueCredential(Arg.Any<string>())
                .Returns(new GuestParticipantCredential(AssignedGuestUserId, GuestToken, default));
            _service = new LobbyService(new LobbyServiceDependencyContext
            {
                LobbyUseCase = _lobbyUseCase,
                ChatMessageUseCase = Substitute.For<ILobbyChatMessageUseCase>(),
                AccountAccessPolicy = accountAccessPolicy,
                GuestCredentialRegistry = credentialRegistry
            }, Substitute.For<ILoggerService>());
        }

        [Test]
        public void JoinLobbyByCode_ForgedGuestIdentifier_JoinsWithServerIdentifier()
        {
            _service.JoinLobbyByCode(LobbyCode, ForgedGuestUserId);

            Assert.That(() => _lobbyUseCase.Received().JoinLobby(LobbyCode, AssignedGuestUserId), Throws.Nothing);
        }

        [Test]
        public void CreateLobby_ForgedGuestIdentifier_CreatesWithServerIdentifier()
        {
            _service.CreateLobby(ForgedGuestUserId, new LobbyConfigurationRequest());

            Assert.That(() => _lobbyUseCase.Received().CreateLobby(AssignedGuestUserId, Arg.Any<LobbyConfiguration>()),
                Throws.Nothing);
        }

        [Test]
        public void JoinLobbyByCode_ForgedGuestIdentifier_ReturnsAssignedIdentifier()
        {
            LobbyResult entryDecision = _service.JoinLobbyByCode(LobbyCode, ForgedGuestUserId);

            Assert.That(entryDecision.GuestUserId, Is.EqualTo(AssignedGuestUserId));
        }

        [Test]
        public void JoinLobbyByCode_ForgedGuestIdentifier_ReturnsIssuedToken()
        {
            LobbyResult entryDecision = _service.JoinLobbyByCode(LobbyCode, ForgedGuestUserId);

            Assert.That(entryDecision.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public void JoinLobbyByCode_RegisteredAccount_DoesNotReturnGuestToken()
        {
            LobbyResult entryDecision = _service.JoinLobbyByCode(LobbyCode, AccountUserId);

            Assert.That(entryDecision.GuestSessionToken, Is.Null);
        }

        [Test]
        public void LeaveLobby_GuestIdentifierWithoutToken_ThrowsParticipantNotAllowedFault()
        {
            TestDelegate leaveWithoutToken = () => _service.LeaveLobby(LobbyCode, ForgedGuestUserId);

            Assert.That(leaveWithoutToken,
                Throws.TypeOf<FaultException>().With.Message.EqualTo(ParticipantNotAllowedFault));
        }
    }
}
