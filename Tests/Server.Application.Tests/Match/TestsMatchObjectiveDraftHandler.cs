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
    public sealed class TestsMatchObjectiveDraftHandler
    {
        private const string LobbyCode = "DRF07";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string WhitespaceLobbyCode = "   ";

        private const int ThreePlayers = 3;
        private const int DefaultTargetMissions = 5;
        private const int FirstSeat = 0;
        private const int SecondSeat = 1;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int OutsiderUserId = 999;

        private const int WrongAttemptId = 88;
        private const int SecondArgIndex = 1;
        private const int VersionOffsetOne = 1;
        private const int ZeroConsecutivePasses = 0;
        private const int RateLimitBurstCount = 4;
        private const int RequestsBeforeLastAllowed = RateLimitBurstCount - 1;
        private const int FirstCardId = 1;
        private const int SecondCardId = 2;
        private const int ThirdCardId = 3;
        private const int FourthCardId = 4;
        private const int ThreePlayerTotalTricks = 13;
        private const long NextWindowMilliseconds = 1000;

        private MatchState _matchState;
        private IMatchClock _matchClock;
        private SequentialIdentifierGenerator _identifierGenerator;
        private MatchUseCase _matchUseCase;

        [SetUp]
        public void SetUp()
        {
            StartTwoObjectiveDraftMatch();
        }

        [Test]
        public void ProcessObjectiveDraftAction_NullSubmission_ReturnsInvalidSubmission()
        {
            ObjectiveDraftSubmission submission = null;

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_BlankLobbyCode_ReturnsInvalidSubmission()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with { LobbyCode = WhitespaceLobbyCode };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_UnknownLobbyCode_ReturnsMatchUnavailable()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with { LobbyCode = UnknownLobbyCode };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.MatchUnavailable));
        }

        [Test]
        public void ProcessObjectiveDraftAction_OutsiderParticipant_ReturnsParticipantNotAllowed()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission();

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, OutsiderUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.ParticipantNotAllowed));
        }

        [Test]
        public void ProcessObjectiveDraftAction_WrongMatchId_ReturnsInvalidSubmission()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with { MatchId = Guid.NewGuid() };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_WrongMissionAttemptId_ReturnsInvalidSubmission()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with { MissionAttemptId = WrongAttemptId };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_PassActionWithSelectedObjectiveId_ReturnsInvalidSubmission()
        {
            Guid objectiveId = _matchState.ObjectiveCardIdsByObjectiveId.Keys.First();
            ObjectiveDraftSubmission submission = CreatePassSubmission() with
            {
                SelectedMissionObjectiveId = objectiveId
            };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_SelectActionWithoutObjectiveId_ReturnsInvalidSubmission()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with
            {
                ObjectiveDraftAction = ObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = null
            };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.InvalidSubmission));
        }

        [Test]
        public void ProcessObjectiveDraftAction_ExpiredSubmissionId_ReturnsSubmissionExpired()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with
            {
                ObjectiveDraftSubmissionId = Guid.NewGuid()
            };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.SubmissionExpired));
        }

        [Test]
        public void ProcessObjectiveDraftAction_LastAllowedRequest_AcceptsSubmission()
        {
            ConsumeRequests(RequestsBeforeLastAllowed);

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(),
                FirstUserId);

            Assert.That(decision.IsAccepted, Is.True);
        }

        [Test]
        public void ProcessObjectiveDraftAction_ExceedingRateLimit_ReturnsRequestLimitReached()
        {
            ConsumeRequests(RateLimitBurstCount);

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(),
                FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.RequestLimitReached));
        }

        [Test]
        public void ProcessObjectiveDraftAction_NextRequestWindow_AcceptsSubmission()
        {
            ConsumeRequests(RateLimitBurstCount);
            _matchClock.GetTimestampMilliseconds().Returns(NextWindowMilliseconds);

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(),
                FirstUserId);

            Assert.That(decision.IsAccepted, Is.True);
        }

        [Test]
        public void ProcessObjectiveDraftAction_AfterPreparationCompleted_ReturnsPreparationCompleted()
        {
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PlayingTricks
            });
            ObjectiveDraftSubmission submission = CreatePassSubmission();

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.PreparationCompleted));
        }

        [Test]
        public void ProcessObjectiveDraftAction_StaleMatchStateVersion_ReturnsStaleMatchState()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission() with
            {
                ExpectedMatchStateVersion = _matchState.MatchStateVersion + VersionOffsetOne
            };

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.StaleMatchState));
        }

        [Test]
        public void ProcessObjectiveDraftAction_WrongTurnParticipant_ReturnsNotDraftTurn()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission();

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, SecondUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.NotDraftTurn));
        }

        [Test]
        public void ProcessObjectiveDraftAction_UnknownObjectiveId_ReturnsObjectiveUnavailable()
        {
            ObjectiveDraftSubmission submission = CreateSelectSubmission(Guid.NewGuid());

            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(ObjectiveDraftRejectionReason.ObjectiveUnavailable));
        }

        [Test]
        public void ProcessObjectiveDraftAction_ValidPassAction_AdvancesDraftTurnClockwise()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission();

            _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(_matchState.MissionAttempt.CurrentObjectiveDraftSeat, Is.EqualTo(SecondSeat));
        }

        [Test]
        public void ProcessObjectiveDraftAction_AllPlayersPassConsecutively_SetsCompletedSelectionFreeCycleTrue()
        {
            _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(), FirstUserId);
            _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(), SecondUserId);

            ObjectiveDraftDecision thirdDecision = _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(),
                ThirdUserId);

            Assert.That(thirdDecision.HasCompletedSelectionFreeCycle, Is.True);
        }

        [Test]
        public void ProcessObjectiveDraftAction_AllPlayersPassConsecutively_ResetsConsecutivePassCount()
        {
            _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(), FirstUserId);
            _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(), SecondUserId);

            _matchUseCase.ProcessObjectiveDraftAction(CreatePassSubmission(), ThirdUserId);

            Assert.That(_matchState.MissionAttempt.ConsecutiveObjectiveDraftPassCount,
                Is.EqualTo(ZeroConsecutivePasses));
        }

        [Test]
        public void ProcessObjectiveDraftAction_RepeatedIdenticalSubmission_ReturnsAcceptedWithoutStateChange()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission();
            _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            ObjectiveDraftDecision replayDecision = _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(replayDecision.HasStateChanged, Is.False);
        }

        [Test]
        public void ProcessObjectiveDraftAction_ReusedSubmissionIdWithDifferentAction_ReturnsIdentityReused()
        {
            ObjectiveDraftSubmission passSubmission = CreatePassSubmission();
            _matchUseCase.ProcessObjectiveDraftAction(passSubmission, FirstUserId);
            Guid objectiveId = _matchState.ObjectiveCardIdsByObjectiveId.Keys.First();
            ObjectiveDraftSubmission alteredSubmission = passSubmission with
            {
                ObjectiveDraftAction = ObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = objectiveId
            };

            ObjectiveDraftDecision replayDecision = _matchUseCase.ProcessObjectiveDraftAction(alteredSubmission,
                FirstUserId);

            Assert.That(replayDecision.RejectionReason,
                Is.EqualTo(ObjectiveDraftRejectionReason.SubmissionIdentityReused));
        }

        [Test]
        public void ProcessObjectiveDraftAction_SelectingLastRemainingObjective_TransitionsToPlayingTricks()
        {
            Guid[] objectiveIds = _matchState.ObjectiveCardIdsByObjectiveId.Keys.ToArray();
            _matchUseCase.ProcessObjectiveDraftAction(CreateSelectSubmission(objectiveIds[FirstSeat]), FirstUserId);

            _matchUseCase.ProcessObjectiveDraftAction(CreateSelectSubmission(objectiveIds[SecondSeat]), SecondUserId);

            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void ProcessObjectiveDraftAction_AcceptedPass_AssignsGeneratedSubmissionIdentifier()
        {
            ObjectiveDraftSubmission submission = CreatePassSubmission();

            _matchUseCase.ProcessObjectiveDraftAction(submission, FirstUserId);

            Assert.That(_matchState.CurrentObjectiveDraftSubmissionId,
                Is.EqualTo(_identifierGenerator.GeneratedIdentifiers.Last()));
        }

        private void ConsumeRequests(int requestCount)
        {
            for (int requestIndex = ZeroConsecutivePasses; requestIndex < requestCount; requestIndex++)
            {
                _matchUseCase.ProcessObjectiveDraftAction(
                    CreatePassSubmission() with { ObjectiveDraftSubmissionId = Guid.NewGuid() }, FirstUserId);
            }
        }

        private void StartTwoObjectiveDraftMatch()
        {
            _matchState = null;
            IMatchStateStore stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(LobbyCode, Arg.Any<Func<MatchState>>())
                .Returns(callInfo => _matchState ?? (_matchState = callInfo.ArgAt<Func<MatchState>>(SecondArgIndex)()));
            stateStore.FindMatch(LobbyCode).Returns(_ => _matchState);
            IMissionDeckDealer deckDealer = Substitute.For<IMissionDeckDealer>();
            deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = ThreePlayerTotalTricks,
                HandsBySeat = new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(FirstCardId), DeckRuleSet.GetCardById(SecondCardId) },
                    new[] { DeckRuleSet.GetCardById(ThirdCardId) },
                    new[] { DeckRuleSet.GetCardById(FourthCardId) }
                }
            });
            deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = FirstCardId, IsRevealed = true },
                new MissionObjective { CardId = SecondCardId, IsRevealed = true }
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
            _matchUseCase.StartMatch(new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = DefaultTargetMissions,
                ParticipantUserIds = new[] { FirstUserId, SecondUserId, ThirdUserId }
            });
        }

        private ObjectiveDraftSubmission CreatePassSubmission()
        {
            return new ObjectiveDraftSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                ObjectiveDraftSubmissionId = _matchState.CurrentObjectiveDraftSubmissionId,
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                ObjectiveDraftAction = ObjectiveDraftAction.Pass,
                SelectedMissionObjectiveId = null
            };
        }

        private ObjectiveDraftSubmission CreateSelectSubmission(Guid objectiveId)
        {
            return CreatePassSubmission() with
            {
                ObjectiveDraftAction = ObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = objectiveId
            };
        }
    }
}
