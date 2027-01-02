using System;
using System.Collections.Generic;
using System.Linq;
using Application;
using Application.Models;
using Application.Ports;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyUseCase
    {
        private const int ZeroUserId = 0;
        private const int FirstParticipantIndex = 0;
        private const int HostUserId = 10;
        private const int SecondUserId = 20;
        private const int ThirdUserId = 30;
        private const int FourthUserId = 40;
        private const int GuestUserId = -7;

        private const byte InvalidZeroMissions = 0;
        private const byte InvalidZeroPlayerLimit = 0;
        private const byte UpdatedMissionCount = 12;
        private const int InitialStateVersion = 1;
        private const int SingleMatchStartCallCount = 1;
        private const int TwoPlayersCount = 2;

        private const string HostUsername = "HostPlayer";
        private const string SecondUsername = "SecondPlayer";
        private const string ThirdUsername = "ThirdPlayer";
        private const string FourthUsername = "FourthPlayer";
        private const string ExpectedGuestUsername = "Guest_0007";
        private const string PrimaryLobbyCode = "AB3K9";
        private const string LowercasePaddedLobbyCode = "  ab3k9  ";
        private const string SecondaryLobbyCode = "CD4M8";
        private const string UnknownLobbyCode = "ZZ9Y8";
        private const string InvalidLobbyCode = "BAD";

        private IAuthenticatedAccountSessionRegistry _accountSessions;
        private ILobbyHostSelection _lobbyHostSelection;
        private IMatchUseCase _matchUseCase;
        private ILobbyCodeGenerator _lobbyCodeGenerator;
        private SequentialIdentifierGenerator _identifierGenerator;
        private ILoggerService _logger;
        private LobbyUseCase _useCase;

        [SetUp]
        public void SetUp()
        {
            _accountSessions = Substitute.For<IAuthenticatedAccountSessionRegistry>();
            _lobbyHostSelection = Substitute.For<ILobbyHostSelection>();
            _matchUseCase = Substitute.For<IMatchUseCase>();
            _lobbyCodeGenerator = Substitute.For<ILobbyCodeGenerator>();
            _identifierGenerator = new SequentialIdentifierGenerator();
            _logger = Substitute.For<ILoggerService>();
            _lobbyCodeGenerator.GenerateCode().Returns(PrimaryLobbyCode, SecondaryLobbyCode);
            RegisterActiveSession(HostUserId, HostUsername);
            RegisterActiveSession(SecondUserId, SecondUsername);
            RegisterActiveSession(ThirdUserId, ThirdUsername);
            RegisterActiveSession(FourthUserId, FourthUsername);
            _lobbyHostSelection.SelectHostUserId(Arg.Any<IReadOnlyList<int>>())
                .Returns(callInfo => callInfo.Arg<IReadOnlyList<int>>()[FirstParticipantIndex]);
            _useCase = CreateUseCase(new PassThroughAccountOperationLock());
        }

        private LobbyUseCase CreateUseCase(IAccountOperationLock accountOperations)
        {
            LobbyUseCaseDependencyContext dependencies = new LobbyUseCaseDependencyContext
            {
                AccountOperations = accountOperations,
                AccountSessions = _accountSessions,
                LobbyHostSelection = _lobbyHostSelection,
                MatchUseCase = _matchUseCase,
                LobbyCodeGenerator = _lobbyCodeGenerator,
                IdentifierGenerator = _identifierGenerator
            };
            return new LobbyUseCase(dependencies, _logger);
        }

        [Test]
        public void CreateLobby_ValidHostAccount_ReturnsSuccessOutcome()
        {
            LobbyConfiguration configuration = CreateConfiguration();

            LobbyActionOutcome outcome = _useCase.CreateLobby(HostUserId, configuration);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void CreateLobby_ValidHostAccount_AssignsGeneratedInstanceIdentifier()
        {
            LobbyConfiguration configuration = CreateConfiguration();

            LobbyActionOutcome outcome = _useCase.CreateLobby(HostUserId, configuration);

            Assert.That(outcome.Lobby.LobbyInstanceId, Is.EqualTo(_identifierGenerator.GeneratedIdentifiers.Last()));
        }

        [Test]
        public void CreateLobby_OutOfBoundsConfiguration_SanitizesTargetMissionCountToDefault()
        {
            LobbyConfiguration configuration = new LobbyConfiguration
            {
                TargetMissionCount = InvalidZeroMissions,
                PlayerLimit = InvalidZeroPlayerLimit,
                IsPrivate = true
            };

            LobbyActionOutcome outcome = _useCase.CreateLobby(HostUserId, configuration);

            Assert.That(outcome.Lobby.TargetMissionCount, Is.EqualTo(LobbyRoomRules.DefaultTargetMissionCount));
        }

        [Test]
        public void CreateLobby_CodeCollision_RegeneratesUniqueLobbyCode()
        {
            _lobbyCodeGenerator.GenerateCode().Returns(PrimaryLobbyCode, PrimaryLobbyCode, SecondaryLobbyCode);
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome secondLobby = _useCase.CreateLobby(SecondUserId, CreateConfiguration());

            Assert.That(secondLobby.Lobby.LobbyCode, Is.EqualTo(SecondaryLobbyCode));
        }

        [Test]
        public void CreateLobby_GuestHostUserId_AssignsGeneratedGuestUsername()
        {
            LobbyConfiguration configuration = CreateConfiguration();

            LobbyActionOutcome outcome = _useCase.CreateLobby(GuestUserId, configuration);

            Assert.That(outcome.AffectedPlayer.Username, Is.EqualTo(ExpectedGuestUsername));
        }

        [Test]
        public void CreateLobby_HostWithoutActiveSession_ReturnsUserNotFoundErrorCode()
        {
            _accountSessions.FindActiveUsername(HostUserId).Returns((string)null);

            LobbyActionOutcome outcome = _useCase.CreateLobby(HostUserId, CreateConfiguration());

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.UserNotFound));
        }

        [Test]
        public void JoinLobby_InvalidCodeFormat_ReturnsValidationErrorCode()
        {
            string invalidCode = InvalidLobbyCode;

            LobbyActionOutcome outcome = _useCase.JoinLobby(invalidCode, SecondUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.ValidationFailed));
        }

        [Test]
        public void JoinLobby_UnknownLobbyCode_ReturnsLobbyNotFoundErrorCode()
        {
            string unknownCode = UnknownLobbyCode;

            LobbyActionOutcome outcome = _useCase.JoinLobby(unknownCode, SecondUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyNotFound));
        }

        [Test]
        public void JoinLobby_LowercasePaddedCodeAndRegisteredPlayer_AddsParticipantToLobby()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.JoinLobby(LowercasePaddedLobbyCode, SecondUserId);

            Assert.That(outcome.Lobby.Players.Count, Is.EqualTo(TwoPlayersCount));
        }

        [Test]
        public void JoinLobby_GuestPlayer_JoinsWithGeneratedGuestUsername()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.JoinLobby(PrimaryLobbyCode, GuestUserId);

            Assert.That(outcome.AffectedPlayer.Username, Is.EqualTo(ExpectedGuestUsername));
        }

        [Test]
        public void JoinLobby_ParticipantAlreadyInLobby_SucceedsWithoutFailure()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            LobbyActionOutcome outcome = _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.None));
        }

        [Test]
        public void JoinLobby_FullLobby_ReturnsLobbyFullErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration(playerLimit: LobbyRoomRules.MinimumPlayerLimit));
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);

            LobbyActionOutcome outcome = _useCase.JoinLobby(PrimaryLobbyCode, FourthUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyFull));
        }

        [Test]
        public void JoinLobby_LobbyAlreadyInGame_ReturnsLobbyInProgressErrorCode()
        {
            CreateThreePlayerInGameLobby();

            LobbyActionOutcome outcome = _useCase.JoinLobby(PrimaryLobbyCode, FourthUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyInProgress));
        }

        [Test]
        public void JoinLobby_PlayerWithoutActiveSession_ReturnsUserNotFoundErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _accountSessions.FindActiveUsername(SecondUserId).Returns((string)null);

            LobbyActionOutcome outcome = _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.UserNotFound));
        }

        [Test]
        public void CreateLobby_SessionRevokedBeforeAccountLock_ReturnsUserNotFoundErrorCode()
        {
            IAccountOperationLock accountOperations = Substitute.For<IAccountOperationLock>();
            accountOperations.ExecuteUnderAccountLock(HostUserId, Arg.Any<Func<LobbyActionOutcome>>())
                .Returns(callInfo => ExecuteAfterHostRevocation(callInfo.Arg<Func<LobbyActionOutcome>>()));
            LobbyUseCase useCase = CreateUseCase(accountOperations);

            LobbyActionOutcome outcome = useCase.CreateLobby(HostUserId, CreateConfiguration());

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.UserNotFound));
        }

        [Test]
        public void LeaveLobby_UnknownLobbyCode_ReturnsLobbyNotFoundErrorCode()
        {
            string unknownCode = UnknownLobbyCode;

            LobbyActionOutcome outcome = _useCase.LeaveLobby(unknownCode, HostUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyNotFound));
        }

        [Test]
        public void LeaveLobby_ParticipantNotInLobby_ReturnsUserNotFoundErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.LeaveLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.UserNotFound));
        }

        [Test]
        public void LeaveLobby_HostLeavesWithRemainingPlayers_TransfersHostViaSelectionPort()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);
            _lobbyHostSelection.SelectHostUserId(Arg.Any<IReadOnlyList<int>>()).Returns(ThirdUserId);

            LobbyActionOutcome outcome = _useCase.LeaveLobby(PrimaryLobbyCode, HostUserId);

            Assert.That(outcome.Lobby.HostUserId, Is.EqualTo(ThirdUserId));
        }

        [Test]
        public void LeaveLobby_LastParticipantLeaves_MarksRoomDisbanded()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.LeaveLobby(PrimaryLobbyCode, HostUserId);

            Assert.That(outcome.IsRoomDisbanded, Is.True);
        }

        [Test]
        public void LeaveLobby_LastParticipantLeaves_RemovesLobbyFromActiveRooms()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.LeaveLobby(PrimaryLobbyCode, HostUserId);

            LobbyActionOutcome joinAfterDisband = _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(joinAfterDisband.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyNotFound));
        }

        [Test]
        public void KickPlayer_HostKicksParticipantInWaitingLobby_ReturnsSuccess()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            LobbyActionOutcome outcome = _useCase.KickPlayer(PrimaryLobbyCode, HostUserId, SecondUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void KickPlayer_KickedParticipantAttemptsReentry_ReturnsReentryDeniedErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.KickPlayer(PrimaryLobbyCode, HostUserId, SecondUserId);

            LobbyActionOutcome reentry = _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(reentry.FailureReason, Is.EqualTo(LobbyFailureReason.KickedParticipantReentryDenied));
        }

        [Test]
        public void KickPlayer_NonHostAttemptsKick_ReturnsValidationErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);

            LobbyActionOutcome outcome = _useCase.KickPlayer(PrimaryLobbyCode, SecondUserId, ThirdUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.ValidationFailed));
        }

        [Test]
        public void KickPlayer_HostAttemptsSelfKick_ReturnsValidationErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.KickPlayer(PrimaryLobbyCode, HostUserId, HostUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.ValidationFailed));
        }

        [Test]
        public void AuthorizeKickedPlayerReentry_HostAuthorizesKickedPlayer_AllowsRejoiningLobby()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.KickPlayer(PrimaryLobbyCode, HostUserId, SecondUserId);
            _useCase.AuthorizeKickedPlayerReentry(PrimaryLobbyCode, HostUserId, SecondUserId);

            LobbyActionOutcome rejoin = _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(rejoin.IsSuccess, Is.True);
        }

        [Test]
        public void AuthorizeKickedPlayerReentry_NonHostParticipantAuthorizesKickedPlayer_AllowsRejoiningLobby()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);
            _useCase.KickPlayer(PrimaryLobbyCode, HostUserId, ThirdUserId);

            LobbyActionOutcome authorization = _useCase.AuthorizeKickedPlayerReentry(PrimaryLobbyCode, SecondUserId,
                ThirdUserId);
            LobbyActionOutcome rejoin = _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);

            Assert.That(authorization.IsSuccess && rejoin.IsSuccess, Is.True);
        }

        [Test]
        public void AuthorizeKickedPlayerReentry_NonParticipantRequestsAuthorization_ReturnsUserNotFoundErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.AuthorizeKickedPlayerReentry(PrimaryLobbyCode, SecondUserId,
                ThirdUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.UserNotFound));
        }

        [Test]
        public void AuthorizeKickedPlayerReentry_ZeroTargetUserId_ReturnsValidationErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.AuthorizeKickedPlayerReentry(PrimaryLobbyCode, HostUserId,
                ZeroUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.ValidationFailed));
        }

        [Test]
        public void AuthorizeKickedPlayerReentry_LobbyInGame_ReturnsLobbyInProgressErrorCode()
        {
            CreateThreePlayerInGameLobby();

            LobbyActionOutcome outcome = _useCase.AuthorizeKickedPlayerReentry(PrimaryLobbyCode, HostUserId,
                FourthUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyInProgress));
        }

        [Test]
        public void UpdatePlayerReadiness_ExistingParticipant_UpdatesReadinessFlag()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            LobbyActionOutcome outcome = _useCase.UpdatePlayerReadiness(PrimaryLobbyCode, SecondUserId, true);

            Assert.That(outcome.AffectedPlayer.IsReady, Is.True);
        }

        [Test]
        public void UpdatePlayerReadiness_UnknownLobbyCode_ReturnsLobbyNotFoundErrorCode()
        {
            string unknownCode = UnknownLobbyCode;

            LobbyActionOutcome outcome = _useCase.UpdatePlayerReadiness(unknownCode, HostUserId, true);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyNotFound));
        }

        [Test]
        public void UpdatePlayerReadiness_ParticipantNotInLobby_ReturnsUserNotFoundErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            LobbyActionOutcome outcome = _useCase.UpdatePlayerReadiness(PrimaryLobbyCode, SecondUserId, true);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.UserNotFound));
        }

        [Test]
        public void GetParticipantUsername_ExistingParticipant_ReturnsParticipantUsername()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            string username = _useCase.GetParticipantUsername(PrimaryLobbyCode, SecondUserId);

            Assert.That(username, Is.EqualTo(SecondUsername));
        }

        [Test]
        public void GetParticipantUsername_UnknownParticipant_ReturnsNull()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());

            string username = _useCase.GetParticipantUsername(PrimaryLobbyCode, SecondUserId);

            Assert.That(username, Is.Null);
        }

        [Test]
        public void UpdateLobbySettings_NonHostRequester_ReturnsHostRequiredErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            LobbyActionOutcome outcome = _useCase.UpdateLobbySettings(PrimaryLobbyCode, SecondUserId,
                CreateConfiguration(targetMissionCount: UpdatedMissionCount));

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.HostRequired));
        }

        [Test]
        public void UpdateLobbySettings_InvalidConfigurationExceedingCurrentPlayers_ReturnsValidationErrorCode()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration(playerLimit: LobbyRoomRules.MaximumPlayerLimit));
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, FourthUserId);

            LobbyActionOutcome outcome = _useCase.UpdateLobbySettings(PrimaryLobbyCode, HostUserId,
                CreateConfiguration(playerLimit: LobbyRoomRules.MinimumPlayerLimit));

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.ValidationFailed));
        }

        [Test]
        public void UpdateLobbySettings_LobbyInGame_ReturnsLobbyInProgressErrorCode()
        {
            CreateThreePlayerInGameLobby();

            LobbyActionOutcome outcome = _useCase.UpdateLobbySettings(PrimaryLobbyCode, HostUserId,
                CreateConfiguration(targetMissionCount: UpdatedMissionCount));

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyInProgress));
        }

        [Test]
        public void UpdateLobbySettings_ChangedRules_ResetsAllParticipantsReadinessToFalse()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.UpdatePlayerReadiness(PrimaryLobbyCode, SecondUserId, true);

            LobbyActionOutcome outcome = _useCase.UpdateLobbySettings(PrimaryLobbyCode, HostUserId,
                CreateConfiguration(targetMissionCount: UpdatedMissionCount));

            Assert.That(outcome.Lobby.Players.All(player => !player.IsReady), Is.True);
        }

        [Test]
        public void UpdateLobbySettings_UnchangedRules_PreservesLobbyStateVersion()
        {
            LobbyConfiguration configuration = CreateConfiguration();
            _useCase.CreateLobby(HostUserId, configuration);

            LobbyActionOutcome outcome = _useCase.UpdateLobbySettings(PrimaryLobbyCode, HostUserId, configuration);

            Assert.That(outcome.Lobby.StateVersion, Is.EqualTo(InitialStateVersion));
        }

        [Test]
        public void StartMatchFromLobby_UnreadyParticipant_ReturnsNotStarted()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);
            _useCase.UpdatePlayerReadiness(PrimaryLobbyCode, SecondUserId, true);

            LobbyMatchStartOutcome outcome = _useCase.StartMatchFromLobby(PrimaryLobbyCode, HostUserId);

            Assert.That(outcome.IsStarted, Is.False);
        }

        [Test]
        public void StartMatchFromLobby_NonHostWithAllPlayersReady_ReturnsNotStarted()
        {
            CreateThreeReadyPlayersWaitingLobby();

            LobbyMatchStartOutcome outcome = _useCase.StartMatchFromLobby(PrimaryLobbyCode, SecondUserId);

            Assert.That(outcome.IsStarted, Is.False);
        }

        [Test]
        public void StartMatchFromLobby_HostWithThreeReadyPlayers_StartsMatchAndSetsIsStartedTrue()
        {
            CreateThreeReadyPlayersWaitingLobby();

            LobbyMatchStartOutcome outcome = _useCase.StartMatchFromLobby(PrimaryLobbyCode, HostUserId);

            Assert.That(outcome.IsStarted, Is.True);
        }

        [Test]
        public void HasActiveMatch_WaitingLobby_ReturnsFalse()
        {
            CreateThreeReadyPlayersWaitingLobby();

            bool hasActiveMatch = _useCase.HasActiveMatch(SecondUserId);

            Assert.That(hasActiveMatch, Is.False);
        }

        [TestCase(SecondUserId, true)]
        [TestCase(FourthUserId, false)]
        public void HasActiveMatch_StartedMatch_ReturnsParticipation(int accountUserId, bool isParticipant)
        {
            CreateThreePlayerInGameLobby();

            bool hasActiveMatch = _useCase.HasActiveMatch(accountUserId);

            Assert.That(hasActiveMatch, Is.EqualTo(isParticipant));
        }

        [Test]
        public void HasActiveMatch_LobbyReturnedToWaiting_ReturnsFalse()
        {
            CreateThreePlayerInGameLobby();
            _useCase.ReturnLobbyToWaitingState(PrimaryLobbyCode);

            bool hasActiveMatch = _useCase.HasActiveMatch(SecondUserId);

            Assert.That(hasActiveMatch, Is.False);
        }

        [Test]
        public void StartMatchFromLobby_HostWithThreeReadyPlayers_StartsMatchWithLobbyInstanceIdentifier()
        {
            Guid startedInstanceId = Guid.Empty;
            _matchUseCase.When(match => match.StartMatch(Arg.Any<MatchStartContext>()))
                .Do(callInfo => startedInstanceId = callInfo.Arg<MatchStartContext>().LobbyInstanceId);
            CreateThreeReadyPlayersWaitingLobby();

            _useCase.StartMatchFromLobby(PrimaryLobbyCode, HostUserId);

            Assert.That(startedInstanceId, Is.EqualTo(_identifierGenerator.GeneratedIdentifiers.Last()));
        }

        [Test]
        public void CanTransitionLobbyToGame_RepeatedHostRequestWhileAlreadyInGame_DoesNotRestartMatch()
        {
            int startCallCount = 0;
            _matchUseCase.When(match => match.StartMatch(Arg.Any<MatchStartContext>())).Do(_ => startCallCount++);
            CreateThreeReadyPlayersWaitingLobby();
            _useCase.CanTransitionLobbyToGame(PrimaryLobbyCode, HostUserId);

            _useCase.CanTransitionLobbyToGame(PrimaryLobbyCode, HostUserId);

            Assert.That(startCallCount, Is.EqualTo(SingleMatchStartCallCount));
        }

        [Test]
        public void ReturnLobbyToWaitingState_ActiveInGameLobby_RestoresWaitingStatus()
        {
            CreateThreePlayerInGameLobby();

            LobbyActionOutcome outcome = _useCase.ReturnLobbyToWaitingState(PrimaryLobbyCode);

            Assert.That(outcome.Lobby.Status, Is.EqualTo(LobbyRoomRules.StatusWaiting));
        }

        [Test]
        public void ReturnLobbyToWaitingState_ActiveInGameLobby_SetsOnlyHostReady()
        {
            CreateThreePlayerInGameLobby();

            LobbyActionOutcome outcome = _useCase.ReturnLobbyToWaitingState(PrimaryLobbyCode);

            Assert.That(outcome.Lobby.Players.All(player => player.IsReady == player.IsHost), Is.True);
        }

        [Test]
        public void ReturnLobbyToWaitingState_UnknownLobbyCode_ReturnsLobbyNotFoundErrorCode()
        {
            string unknownCode = UnknownLobbyCode;

            LobbyActionOutcome outcome = _useCase.ReturnLobbyToWaitingState(unknownCode);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyNotFound));
        }

        [Test]
        public void DisconnectLobbyParticipant_WaitingLobby_RemovesDisconnectedParticipant()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);

            LobbyActionOutcome outcome = _useCase.DisconnectLobbyParticipant(PrimaryLobbyCode, SecondUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void DisconnectLobbyParticipant_InGameLobby_ReturnsLobbyInProgressErrorCode()
        {
            CreateThreePlayerInGameLobby();

            LobbyActionOutcome outcome = _useCase.DisconnectLobbyParticipant(PrimaryLobbyCode, SecondUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(LobbyFailureReason.LobbyInProgress));
        }

        private LobbyActionOutcome ExecuteAfterHostRevocation(Func<LobbyActionOutcome> operation)
        {
            _accountSessions.FindActiveUsername(HostUserId).Returns((string)null);
            return operation();
        }

        private void RegisterActiveSession(int userId, string username)
        {
            _accountSessions.FindActiveUsername(userId).Returns(username);
        }

        private static LobbyConfiguration CreateConfiguration(
            byte targetMissionCount = LobbyRoomRules.DefaultTargetMissionCount,
            byte playerLimit = LobbyRoomRules.DefaultPlayerLimit, bool isPrivate = true)
        {
            return new LobbyConfiguration
            {
                TargetMissionCount = targetMissionCount,
                PlayerLimit = playerLimit,
                IsPrivate = isPrivate
            };
        }

        private void CreateThreeReadyPlayersWaitingLobby()
        {
            _useCase.CreateLobby(HostUserId, CreateConfiguration());
            _useCase.JoinLobby(PrimaryLobbyCode, SecondUserId);
            _useCase.JoinLobby(PrimaryLobbyCode, ThirdUserId);
            _useCase.UpdatePlayerReadiness(PrimaryLobbyCode, SecondUserId, true);
            _useCase.UpdatePlayerReadiness(PrimaryLobbyCode, ThirdUserId, true);
        }

        private void CreateThreePlayerInGameLobby()
        {
            CreateThreeReadyPlayersWaitingLobby();
            _useCase.StartMatchFromLobby(PrimaryLobbyCode, HostUserId);
        }

        private sealed class PassThroughAccountOperationLock : IAccountOperationLock
        {
            public T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation)
            {
                return operation();
            }
        }
    }
}
