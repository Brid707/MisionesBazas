using System;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsMatchUseCase
    {
        private const string TestLobbyCode = "TEST1";
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int TotalDeckCards = 40;
        private const int FirstSeatIndex = 0;
        private const int FirstCardIndex = 0;
        private const int SecondCardIndex = 1;
        private const int SecondArgIndex = 1;
        private const int TamperedSentinelId = -999;
        private const int UnknownUserId = 9999;
        private const int InvalidCardId = -1;
        private const int FirstUserId = 101;
        private const int DefaultTargetMissions = 5;
        private const int DeterministicSeed = 173;
        private const int ExpectedSingleDealCount = 1;
        private const int SingleStepDelta = 1;
        private const int SinglePlayedCardCount = 1;

        private MatchUseCase _matchUseCase;
        private MatchState _matchState;
        private IMissionDeckDealer _deckDealer;
        private SequentialIdentifierGenerator _identifierGenerator;
        private MatchStartContext _startContext;
        private ObjectiveDraftDecision _draftDecision;

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void GetPlayerMatch_AllParticipants_DealsFullDeckAcrossHands(int participantCount)
        {
            StartTestMatch(participantCount);

            int[] dealtCardIds = GetAllHandCardIds();

            Assert.That(dealtCardIds.Length, Is.EqualTo(TotalDeckCards));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void GetPlayerMatch_AllParticipants_DealsDistinctCardsAcrossHands(int participantCount)
        {
            StartTestMatch(participantCount);

            int[] dealtCardIds = GetAllHandCardIds();

            Assert.That(dealtCardIds, Is.Unique);
        }

        [TestCase(ThreePlayers, 0)]
        [TestCase(ThreePlayers, 1)]
        [TestCase(ThreePlayers, 2)]
        [TestCase(FourPlayers, 0)]
        [TestCase(FourPlayers, 1)]
        [TestCase(FourPlayers, 2)]
        [TestCase(FourPlayers, 3)]
        public void GetPlayerMatch_ValidParticipant_ExposesOwnHand(int participantCount,
            int participantSeat)
        {
            StartTestMatch(participantCount);
            int participantId = _startContext.ParticipantUserIds[participantSeat];

            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, participantId);

            Assert.That(snapshot.OwnHandCardIds, Is.EquivalentTo(_matchState.PlayerHandCardIdsBySeat[participantSeat]));
        }

        [TestCase(ThreePlayers, 0)]
        [TestCase(ThreePlayers, 1)]
        [TestCase(ThreePlayers, 2)]
        [TestCase(FourPlayers, 0)]
        [TestCase(FourPlayers, 1)]
        [TestCase(FourPlayers, 2)]
        [TestCase(FourPlayers, 3)]
        public void GetPlayerMatch_ValidParticipant_ExposesRemainingHandCounts(int participantCount,
            int participantSeat)
        {
            StartTestMatch(participantCount);
            int participantId = _startContext.ParticipantUserIds[participantSeat];

            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, participantId);

            Assert.That(snapshot.RemainingHandCardCounts,
                Is.EqualTo(_matchState.PlayerHandCardIdsBySeat.Select(hand => hand.Count)));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void GetPlayerMatch_ModifiedSnapshotHand_DoesNotMutateAuthoritativeHand(int participantCount)
        {
            StartTestMatch(participantCount);
            int participantId = _startContext.ParticipantUserIds[FirstSeatIndex];
            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, participantId);

            snapshot.OwnHandCardIds[FirstCardIndex] = TamperedSentinelId;

            Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, participantId).OwnHandCardIds,
                Does.Not.Contain(TamperedSentinelId));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void GetPlayerMatch_ModifiedSnapshotParticipants_DoesNotMutateMatchParticipants(int participantCount)
        {
            StartTestMatch(participantCount);
            int participantId = _startContext.ParticipantUserIds[FirstSeatIndex];
            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, participantId);

            snapshot.ParticipantUserIds[FirstSeatIndex] = TamperedSentinelId;

            Assert.That(_matchState.ParticipantUserIds, Does.Not.Contain(TamperedSentinelId));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void GetPlayerMatch_UnknownParticipant_ReturnsNoSnapshot(int participantCount)
        {
            StartTestMatch(participantCount);

            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, UnknownUserId);

            Assert.That(snapshot, Is.Null);
        }

        [Test]
        public void StartMatch_NewMatch_AssignsGeneratedMatchIdentifier()
        {
            StartTestMatch(ThreePlayers);

            Guid matchId = _matchState.MatchId;

            Assert.That(_identifierGenerator.GeneratedIdentifiers, Does.Contain(matchId));
        }

        [Test]
        public void StartMatch_NewMatch_AssignsGeneratedObjectiveIdentifiers()
        {
            StartTestMatch(ThreePlayers);

            Guid[] objectiveIds = _matchState.ObjectiveCardIdsByObjectiveId.Keys.ToArray();

            Assert.That(objectiveIds, Is.Not.Empty.And.SubsetOf(_identifierGenerator.GeneratedIdentifiers));
        }

        [Test]
        public void StartMatch_NewMatch_AssignsGeneratedPreparationStageIdentifier()
        {
            StartTestMatch(ThreePlayers);

            Guid preparationStageId = _matchState.MissionPreparationStageId;

            Assert.That(_identifierGenerator.GeneratedIdentifiers, Does.Contain(preparationStageId));
        }

        [Test]
        public void StartMatch_NewMatch_AssignsGeneratedDraftSubmissionIdentifier()
        {
            StartTestMatch(ThreePlayers);

            Guid draftSubmissionId = _matchState.CurrentObjectiveDraftSubmissionId;

            Assert.That(_identifierGenerator.GeneratedIdentifiers, Does.Contain(draftSubmissionId));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void StartMatch_RepeatedRequest_PreservesMatchIdentity(int participantCount)
        {
            StartTestMatch(participantCount);
            Guid originalMatchId = _matchState.MatchId;

            Guid repeatedMatchId = _matchUseCase.StartMatch(_startContext);

            Assert.That(repeatedMatchId, Is.EqualTo(originalMatchId));
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void StartMatch_RepeatedRequest_DoesNotRedeal(int participantCount)
        {
            StartTestMatch(participantCount);

            _matchUseCase.StartMatch(_startContext);

            Assert.That(_deckDealer.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IMissionDeckDealer.CreateMissionDeal)), Is.EqualTo(ExpectedSingleDealCount));
        }

        [Test]
        public void ProcessObjectiveDraftAction_InitialObjective_AcceptsSelection()
        {
            PrepareFirstTurn();

            Assert.That(_draftDecision.IsAccepted, Is.True);
        }

        [Test]
        public void ProcessObjectiveDraftAction_InitialObjective_StartsPlayingPhase()
        {
            PrepareFirstTurn();

            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void PlayCard_ValidSubmission_AcceptsCard()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, snapshot.CurrentTurnPlayerUserId);

            Assert.That(decision.IsAccepted, Is.True);
        }

        [Test]
        public void PlayCard_RepeatedSubmission_IsAccepted()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();

            CardPlayDecision repeatedDecision = _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(repeatedDecision.IsAccepted, Is.True);
        }

        [Test]
        public void PlayCard_RepeatedSubmission_ReturnsOriginalCommittedVersion()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();

            CardPlayDecision repeatedDecision = _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(repeatedDecision.CommittedMatchStateVersion,
                Is.EqualTo(scenario.FirstDecision.CommittedMatchStateVersion));
        }

        [Test]
        public void PlayCard_RepeatedSubmission_AdvancesStateVersionOnce()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();

            _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(_matchState.MatchStateVersion,
                Is.EqualTo(scenario.Snapshot.MatchStateVersion + SingleStepDelta));
        }

        [Test]
        public void PlayCard_RepeatedSubmission_KeepsSingleCardOnTable()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();

            _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(_matchState.CurrentTrickCardPlays.Count, Is.EqualTo(SinglePlayedCardCount));
        }

        [Test]
        public void PlayCard_RepeatedSubmission_RemovesSingleCardFromHand()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();

            _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, scenario.PlayerId).OwnHandCardIds.Length,
                Is.EqualTo(scenario.Snapshot.OwnHandCardIds.Length - SingleStepDelta));
        }

        [Test]
        public void PlayCard_ReusedIdentityWithDifferentCard_RejectsAlteredRequest()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();
            _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);
            scenario.Submission.CardId = scenario.Snapshot.OwnHandCardIds[SecondCardIndex];

            CardPlayDecision alteredDecision = _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(alteredDecision.RejectionReason, Is.EqualTo(MatchRejectionReason.SubmissionIdentityReused));
        }

        [Test]
        public void PlayCard_ForgedCard_RejectsCardNotInHand()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            submission.CardId = InvalidCardId;

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, snapshot.CurrentTurnPlayerUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.CardNotInHand));
        }

        [Test]
        public void PlayCard_ForgedCard_PreservesStateVersion()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            submission.CardId = InvalidCardId;

            _matchUseCase.PlayCard(submission, snapshot.CurrentTurnPlayerUserId);

            Assert.That(_matchState.MatchStateVersion, Is.EqualTo(snapshot.MatchStateVersion));
        }

        [Test]
        public void PlayCard_ForgedCard_LeavesTableEmpty()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            submission.CardId = InvalidCardId;

            _matchUseCase.PlayCard(submission, snapshot.CurrentTurnPlayerUserId);

            Assert.That(_matchState.CurrentTrickCardPlays, Is.Empty);
        }

        private void StartTestMatch(int participantCount)
        {
            _matchState = null;
            IMatchStateStore stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(TestLobbyCode, Arg.Any<Func<MatchState>>())
                .Returns(call => _matchState ?? (_matchState = call.ArgAt<Func<MatchState>>(SecondArgIndex)()));
            stateStore.FindMatch(TestLobbyCode).Returns(_ => _matchState);
            _deckDealer = Substitute.For<IMissionDeckDealer>();
            _deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(call
                => MissionObjectiveDealRuleSet.DrawObjectives(call.Arg<MissionDefinition>(),
                    new Random(DeterministicSeed)));
            _deckDealer.CreateMissionDeal(participantCount).Returns(_ => DeckDealRuleSet.DealCards(DeckRuleSet
                .CreateStandardDeck(), participantCount));
            _identifierGenerator = new SequentialIdentifierGenerator();
            _matchUseCase = new MatchUseCase(stateStore, _deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = Substitute.For<IMatchClock>(),
                IdentifierGenerator = _identifierGenerator,
                ParticipantPresence = Substitute.For<IMatchParticipantPresence>(),
                Logger = NullLoggerService.Instance
            });
            _startContext = new MatchStartContext
            {
                LobbyCode = TestLobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = DefaultTargetMissions,
                ParticipantUserIds = Enumerable.Range(FirstUserId, participantCount).ToArray()
            };
            _matchUseCase.StartMatch(_startContext);
        }

        private int[] GetAllHandCardIds()
        {
            return _startContext.ParticipantUserIds
                .SelectMany(id => _matchUseCase.GetPlayerMatch(TestLobbyCode, id).OwnHandCardIds).ToArray();
        }

        private PlayerMatchSnapshot PrepareFirstTurn()
        {
            StartTestMatch(ThreePlayers);
            int draftingPlayerId = _matchState.ParticipantUserIds[_matchState.MissionCaptainSeat];
            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, draftingPlayerId);
            _draftDecision = _matchUseCase.ProcessObjectiveDraftAction(new ObjectiveDraftSubmission
            {
                LobbyCode = TestLobbyCode,
                MatchId = snapshot.MatchId,
                MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                ObjectiveDraftSubmissionId = snapshot.MissionPreparation.AvailableObjectiveDraftSubmissionId.Value,
                ExpectedMatchStateVersion = snapshot.MatchStateVersion,
                ObjectiveDraftAction = ObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = snapshot.MissionPreparation.Objectives.Single().MissionObjectiveId
            }, draftingPlayerId);
            return _matchUseCase.GetPlayerMatch(TestLobbyCode,
                _matchState.ParticipantUserIds[_matchState.CurrentTurnPlayerSeat]);
        }

        private static CardPlaySubmission CreateSubmission(PlayerMatchSnapshot snapshot)
        {
            return new CardPlaySubmission
            {
                LobbyCode = TestLobbyCode,
                MatchId = snapshot.MatchId,
                MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                CardPlaySubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = snapshot.MatchStateVersion,
                CardId = snapshot.OwnHandCardIds[FirstCardIndex]
            };
        }

        private CommittedPlayScenario CreateCommittedPlay()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            int playerId = snapshot.CurrentTurnPlayerUserId;
            CardPlayDecision firstDecision = _matchUseCase.PlayCard(submission, playerId);
            return new CommittedPlayScenario
            {
                Snapshot = snapshot,
                Submission = submission,
                PlayerId = playerId,
                FirstDecision = firstDecision
            };
        }

        private sealed class CommittedPlayScenario
        {
            public PlayerMatchSnapshot Snapshot { get; set; }
            public CardPlaySubmission Submission { get; set; }
            public int PlayerId { get; set; }
            public CardPlayDecision FirstDecision { get; set; }
        }
    }
}
