using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchSpecialPreparationHandler
    {
        private const string LobbyCode = "PRP07";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string OversizedLobbyCode = "ABCDEFGHIJKLMNOPQ";

        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int TargetMissions = 50;
        private const int Mission11 = 11;
        private const int Mission20 = 20;
        private const int Mission33 = 33;
        private const int Mission46 = 46;
        private const int Mission50 = 50;

        private const int FirstSeat = 0;
        private const int SecondSeat = 1;
        private const int ThirdSeat = 2;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourthUserId = 104;
        private const int ZeroUserId = 0;
        private const int OutsiderUserId = 999;

        private const int SecondArgIndex = 1;
        private const int WrongAttemptId = 77;
        private const int VersionOffsetOne = 1;
        private const int ZeroRequests = 0;
        private const int RateLimitBurstCount = 4;
        private const int RequestsBeforeLastAllowed = RateLimitBurstCount - 1;
        private const int InvalidActionValue = 999;
        private const int ThreePlayerTotalTricks = 13;
        private const int FourPlayerTotalTricks = 10;

        private const int DiamondOneCardId = 1;
        private const int DiamondTwoCardId = 2;
        private const int ClubOneCardId = 10;
        private const int HeartNineCardId = MissionObjectiveDealRuleSet.HeartNineCardId;
        private const int SpadeOneCardId = 28;
        private const long NextWindowMilliseconds = 1000;

        private MatchState _matchState;
        private IMatchClock _matchClock;
        private SequentialIdentifierGenerator _identifierGenerator;
        private MatchUseCase _matchUseCase;

        [Test]
        public void ProcessMissionPreparation_NullRequest_ReturnsInvalidSubmission()
        {
            StartPreparationMatch(Mission11);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(null, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidSubmission));
        }

        [Test]
        public void ProcessMissionPreparation_OversizedLobbyCode_ReturnsInvalidSubmission()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with
            {
                LobbyCode = OversizedLobbyCode
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidSubmission));
        }

        [Test]
        public void ProcessMissionPreparation_UnknownLobbyCode_ReturnsMatchUnavailable()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with
            {
                LobbyCode = UnknownLobbyCode
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.MatchUnavailable));
        }

        [Test]
        public void ProcessMissionPreparation_OutsiderParticipant_ReturnsParticipantNotAllowed()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, OutsiderUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.ParticipantNotAllowed));
        }

        [Test]
        public void ProcessMissionPreparation_WrongMatchId_ReturnsInvalidSubmission()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with { MatchId = Guid.NewGuid() };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidSubmission));
        }

        [Test]
        public void ProcessMissionPreparation_UndefinedActionEnum_ReturnsInvalidSubmission()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with
            {
                Action = (MissionPreparationAction)InvalidActionValue
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidSubmission));
        }

        [Test]
        public void ProcessMissionPreparation_AssignRoleWithZeroTarget_ReturnsInvalidSubmission()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(ZeroUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidSubmission));
        }

        [Test]
        public void ProcessMissionPreparation_BlindResponseWithPendingValue_ReturnsInvalidSubmission()
        {
            StartPreparationMatch(Mission20);
            MissionPreparationRequest request = CreateBlindResponseRequest(BlindObjectiveCapableResponse.Pending);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, SecondUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidSubmission));
        }

        [Test]
        public void ProcessMissionPreparation_WrongMissionAttemptId_ReturnsWrongMissionAttempt()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with
            {
                MissionAttemptId = WrongAttemptId
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.WrongMissionAttempt));
        }

        [Test]
        public void ProcessMissionPreparation_MismatchedStageId_ReturnsStageMismatch()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with
            {
                MissionPreparationStageId = Guid.NewGuid()
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.StageMismatch));
        }

        [Test]
        public void ProcessMissionPreparation_StaleMatchStateVersion_ReturnsStaleMatchState()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId) with
            {
                ExpectedMatchStateVersion = _matchState.MatchStateVersion + VersionOffsetOne
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.StaleMatchState));
        }

        [Test]
        public void ProcessMissionPreparation_LastAllowedRequest_AcceptsRequest()
        {
            StartPreparationMatch(Mission11);
            ConsumeRequests(RequestsBeforeLastAllowed);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(
                CreateAssignRoleRequest(SecondUserId), FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.None));
        }

        [Test]
        public void ProcessMissionPreparation_ExceedingRateLimit_ReturnsRequestLimitReached()
        {
            StartPreparationMatch(Mission11);
            ConsumeRequests(RateLimitBurstCount);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(
                CreateAssignRoleRequest(SecondUserId), FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.RequestLimitReached));
        }

        [Test]
        public void ProcessMissionPreparation_NextRequestWindow_AcceptsRequest()
        {
            StartPreparationMatch(Mission11);
            ConsumeRequests(RateLimitBurstCount);
            _matchClock.GetTimestampMilliseconds().Returns(NextWindowMilliseconds);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(
                CreateAssignRoleRequest(SecondUserId), FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.None));
        }

        [Test]
        public void ProcessMissionPreparation_AcceptedRole_AssignsGeneratedStageIdentifier()
        {
            StartPreparationMatch(Mission11);

            _matchUseCase.ProcessMissionPreparation(CreateAssignRoleRequest(SecondUserId), FirstUserId);

            Assert.That(_matchState.MissionPreparationStageId,
                Is.EqualTo(_identifierGenerator.GeneratedIdentifiers.Last()));
        }

        [Test]
        public void ProcessMissionPreparation_NonCaptainAssignsMission11Role_ReturnsCaptainRequired()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(ThirdUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, SecondUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.CaptainRequired));
        }

        [Test]
        public void ProcessMissionPreparation_CaptainAssignsMission11SilencedPlayer_SetsSilencedSeat()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId);

            _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(_matchState.MissionAttempt.RoleConfig.SilencedPlayerSeat, Is.EqualTo(SecondSeat));
        }

        [Test]
        public void ProcessMissionPreparation_CaptainAssignsMission11SilencedPlayer_TransitionsToObjectiveDrafting()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId);

            _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.ObjectiveDrafting));
        }

        [Test]
        public void ProcessMissionPreparation_Mission20CaptainAssignsBeforeResponses_ReturnsResponsesPending()
        {
            StartPreparationMatch(Mission20);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.ResponsesPending));
        }

        [Test]
        public void ProcessMissionPreparation_Mission20DuplicateBlindResponse_ReturnsAlreadyAnswered()
        {
            StartPreparationMatch(Mission20);
            _matchUseCase.ProcessMissionPreparation(CreateBlindResponseRequest(BlindObjectiveCapableResponse.Yes),
                SecondUserId);

            MissionPreparationCommit duplicate = _matchUseCase.ProcessMissionPreparation(
                CreateBlindResponseRequest(BlindObjectiveCapableResponse.No), SecondUserId);

            Assert.That(duplicate.Rejection, Is.EqualTo(MissionPreparationRejection.AlreadyAnswered));
        }

        [Test]
        public void ProcessMissionPreparation_Mission20ConcurrentSecondResponseWithOpenedVersion_Succeeds()
        {
            StartPreparationMatch(Mission20);
            long openedVersion = _matchState.PreparationStageOpenedVersion;
            _matchUseCase.ProcessMissionPreparation(CreateBlindResponseRequest(BlindObjectiveCapableResponse.Yes),
                SecondUserId);
            MissionPreparationRequest secondResponse = CreateBlindResponseRequest(BlindObjectiveCapableResponse.No) with
            {
                ExpectedMatchStateVersion = openedVersion
            };

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(secondResponse, ThirdUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.None));
        }

        [Test]
        public void ProcessMissionPreparation_Mission20CaptainAssignsAfterAllResponses_TransitionsToPlayingTricks()
        {
            StartPreparationMatch(Mission20);
            _matchUseCase.ProcessMissionPreparation(CreateBlindResponseRequest(BlindObjectiveCapableResponse.Yes),
                SecondUserId);
            _matchUseCase.ProcessMissionPreparation(CreateBlindResponseRequest(BlindObjectiveCapableResponse.No),
                ThirdUserId);

            _matchUseCase.ProcessMissionPreparation(CreateAssignRoleRequest(SecondUserId), FirstUserId);

            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void ProcessMissionPreparation_Mission20CaptainAssignsSelfAfterResponses_ReturnsInvalidTarget()
        {
            StartPreparationMatch(Mission20);
            _matchUseCase.ProcessMissionPreparation(CreateBlindResponseRequest(BlindObjectiveCapableResponse.Yes),
                SecondUserId);
            _matchUseCase.ProcessMissionPreparation(CreateBlindResponseRequest(BlindObjectiveCapableResponse.No),
                ThirdUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(
                CreateAssignRoleRequest(FirstUserId), FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidTarget));
        }

        [Test]
        public void ProcessMissionPreparation_Mission33CaptainAssignsSingleTrickWinner_SetsAssignedSeat()
        {
            StartPreparationMatch(Mission33);
            MissionPreparationRequest request = CreateAssignRoleRequest(ThirdUserId);

            _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(_matchState.MissionAttempt.RoleConfig.SingleTrickWinnerSeat, Is.EqualTo(ThirdSeat));
        }

        [Test]
        public void ProcessMissionPreparation_Mission46HeartNineOwnerIdentifiesSelf_TransitionsToPlayingTricks()
        {
            StartPreparationMatch(Mission46, new MissionRoleConfiguration { HeartNineOwnerSeat = SecondSeat });
            MissionPreparationRequest request = CreateIdentifyHeartNineRequest();

            _matchUseCase.ProcessMissionPreparation(request, SecondUserId);

            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void ProcessMissionPreparation_Mission46WrongParticipantIdentifiesHeartNine_ReturnsInvalidTarget()
        {
            StartPreparationMatch(Mission46, new MissionRoleConfiguration { HeartNineOwnerSeat = SecondSeat });
            MissionPreparationRequest request = CreateIdentifyHeartNineRequest();

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidTarget));
        }

        [Test]
        public void ProcessMissionPreparation_Mission50NonCaptainAssignsDistribution_ReturnsCaptainRequired()
        {
            StartPreparationMatch(Mission50, playerCount: FourPlayers);
            MissionPreparationRequest request = CreateDistributionRequest(FirstUserId, SecondUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, SecondUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.CaptainRequired));
        }

        [Test]
        public void ProcessMissionPreparation_Mission50CaptainAssignsDuplicateSeats_ReturnsInvalidTarget()
        {
            StartPreparationMatch(Mission50, playerCount: FourPlayers);
            MissionPreparationRequest request = CreateDistributionRequest(SecondUserId, SecondUserId);

            MissionPreparationCommit commit = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(MissionPreparationRejection.InvalidTarget));
        }

        [Test]
        public void ProcessMissionPreparation_Mission50CaptainAssignsDistinctSeats_TransitionsToPlayingTricks()
        {
            StartPreparationMatch(Mission50, playerCount: FourPlayers);
            MissionPreparationRequest request = CreateDistributionRequest(SecondUserId, ThirdUserId);

            _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void ProcessMissionPreparation_RepeatedIdenticalRequest_ReturnsNoStateChange()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest request = CreateAssignRoleRequest(SecondUserId);
            _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            MissionPreparationCommit replay = _matchUseCase.ProcessMissionPreparation(request, FirstUserId);

            Assert.That(replay.HasStateChanged, Is.False);
        }

        [Test]
        public void ProcessMissionPreparation_ReusedSubmissionIdWithDifferentTarget_ReturnsIdentityReused()
        {
            StartPreparationMatch(Mission11);
            MissionPreparationRequest firstRequest = CreateAssignRoleRequest(SecondUserId);
            _matchUseCase.ProcessMissionPreparation(firstRequest, FirstUserId);
            MissionPreparationRequest alteredRequest = firstRequest with { SelectedParticipantUserId = ThirdUserId };

            MissionPreparationCommit replay = _matchUseCase.ProcessMissionPreparation(alteredRequest, FirstUserId);

            Assert.That(replay.Rejection, Is.EqualTo(MissionPreparationRejection.SubmissionIdentityReused));
        }

        private void ConsumeRequests(int requestCount)
        {
            for (int requestIndex = ZeroRequests; requestIndex < requestCount; requestIndex++)
            {
                _matchUseCase.ProcessMissionPreparation(
                    CreateAssignRoleRequest(SecondUserId) with { MissionPreparationStageId = Guid.NewGuid() },
                    FirstUserId);
            }
        }

        private void StartPreparationMatch(int missionNumber, MissionRoleConfiguration initialRoles = null,
            int playerCount = ThreePlayers)
        {
            _matchState = null;
            IMatchStateStore stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(LobbyCode, Arg.Any<Func<MatchState>>())
                .Returns(callInfo => _matchState ?? (_matchState = callInfo.ArgAt<Func<MatchState>>(SecondArgIndex)()));
            stateStore.FindMatch(LobbyCode).Returns(_ => _matchState);
            IMissionDeckDealer deckDealer = Substitute.For<IMissionDeckDealer>();
            deckDealer.CreateMissionDeal(playerCount).Returns(_ => CreateDeal(playerCount));
            deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = DiamondOneCardId, IsRevealed = false }
            });
            _matchClock = Substitute.For<IMatchClock>();
            _identifierGenerator = new SequentialIdentifierGenerator();
            _matchUseCase = new MatchUseCase(stateStore, deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = _matchClock,
                IdentifierGenerator = _identifierGenerator,
                ParticipantPresence = Substitute.For<IMatchParticipantPresence>(),
                Logger = NullLoggerService.Instance
            });
            int[] participantUserIds = playerCount == FourPlayers
                ? new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId }
                : new[] { FirstUserId, SecondUserId, ThirdUserId };
            _matchUseCase.StartMatch(new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = TargetMissions,
                ParticipantUserIds = participantUserIds
            });
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                MissionNumber = missionNumber,
                Phase = MissionAttemptPhase.RoleAndPreparation,
                RoleConfig = initialRoles ?? MissionRoleConfiguration.Default
            });
        }

        private static MissionDeal CreateDeal(int playerCount)
        {
            IReadOnlyList<Card>[] hands = playerCount == FourPlayers
                ? new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId) },
                    new[] { DeckRuleSet.GetCardById(HeartNineCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubOneCardId) },
                    new[] { DeckRuleSet.GetCardById(SpadeOneCardId) }
                }
                : new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(DiamondTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(HeartNineCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubOneCardId) }
                };
            return new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = playerCount == FourPlayers ? FourPlayerTotalTricks : ThreePlayerTotalTricks,
                HandsBySeat = hands
            };
        }

        private MissionPreparationRequest CreateAssignRoleRequest(int selectedParticipantUserId)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                MissionPreparationStageId = _matchState.MissionPreparationStageId,
                MissionPreparationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                Action = MissionPreparationAction.AssignRole,
                SelectedParticipantUserId = selectedParticipantUserId,
                Response = BlindObjectiveCapableResponse.Pending
            };
        }

        private MissionPreparationRequest CreateBlindResponseRequest(BlindObjectiveCapableResponse response)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                MissionPreparationStageId = _matchState.MissionPreparationStageId,
                MissionPreparationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                Action = MissionPreparationAction.RecordBlindResponse,
                Response = response
            };
        }

        private MissionPreparationRequest CreateIdentifyHeartNineRequest()
        {
            return new MissionPreparationRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                MissionPreparationStageId = _matchState.MissionPreparationStageId,
                MissionPreparationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                Action = MissionPreparationAction.IdentifyHeartNineOwner,
                Response = BlindObjectiveCapableResponse.Pending
            };
        }

        private MissionPreparationRequest CreateDistributionRequest(int firstFourUserId, int lastTrickUserId)
        {
            return new MissionPreparationRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                MissionPreparationStageId = _matchState.MissionPreparationStageId,
                MissionPreparationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                Action = MissionPreparationAction.AssignTrickDistribution,
                FirstFourTricksWinnerParticipantUserId = firstFourUserId,
                LastTrickWinnerParticipantUserId = lastTrickUserId,
                Response = BlindObjectiveCapableResponse.Pending
            };
        }
    }
}
