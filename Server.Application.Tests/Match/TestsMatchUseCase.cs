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
        private MatchUseCase _matchUseCase;
        private MatchState _matchState;
        private IMissionDeckDealer _deckDealer;
        private MatchStartContext _startContext;
        private ObjectiveDraftDecision _draftDecision;
        [TestCase(3)]
        [TestCase(4)]
        public void GetPlayerMatch_AllParticipants_IncludesFortyDistinctCardsAcrossHands(int participantCount)
        {
            StartTestMatch(participantCount);

            PlayerMatchSnapshot[] snapshots = _startContext.ParticipantUserIds.Select(id => _matchUseCase
                .GetPlayerMatch(TestLobbyCode, id)).ToArray();

            Assert.Multiple(() =>
            {
                Assert.That(snapshots.SelectMany(snapshot => snapshot.OwnHandCardIds).Distinct().Count(), Is.EqualTo(40));
                Assert.That(snapshots.SelectMany(snapshot => snapshot.OwnHandCardIds).Count(), Is.EqualTo(40));
            });
        }

        [TestCase(3, 0)]
        [TestCase(3, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 0)]
        [TestCase(4, 1)]
        [TestCase(4, 2)]
        [TestCase(4, 3)]
        public void GetPlayerMatch_ValidParticipant_ExposesOwnHandAndOpponentsCounts(int participantCount,
            int participantSeat)
        {
            StartTestMatch(participantCount);
            int participantId = _startContext.ParticipantUserIds[participantSeat];

            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, participantId);

            Assert.Multiple(() =>
            {
                Assert.That(snapshot.OwnHandCardIds,
                    Is.EquivalentTo(_matchState.PlayerHandCardIdsBySeat[participantSeat]));
                Assert.That(snapshot.RemainingHandCardCounts,
                    Is.EqualTo(_matchState.PlayerHandCardIdsBySeat.Select(hand => hand.Count)));
            });
        }

        [TestCase(3)]
        [TestCase(4)]
        public void GetPlayerMatch_ModifiedSnapshot_DoesNotMutateAuthoritativeMatchState(int participantCount)
        {
            StartTestMatch(participantCount);
            int participantId = _startContext.ParticipantUserIds[0];
            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, participantId);

            snapshot.OwnHandCardIds[0] = -999;
            snapshot.ParticipantUserIds[0] = -999;

            Assert.Multiple(() =>
            {
                Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, participantId).OwnHandCardIds,
                    Does.Not.Contain(-999));
                Assert.That(_matchState.ParticipantUserIds, Does.Not.Contain(-999));
            });
        }

        [TestCase(3)]
        [TestCase(4)]
        public void GetPlayerMatch_UnknownParticipant_ReturnsNoSnapshot(int participantCount)
        {
            StartTestMatch(participantCount);

            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, 9999);

            Assert.That(snapshot, Is.Null);
        }

        [TestCase(3)]
        [TestCase(4)]
        public void StartMatch_RepeatedRequest_PreservesIdentityWithoutRedeal(int participantCount)
        {
            StartTestMatch(participantCount);
            Guid originalMatchId = _matchState.MatchId;

            Guid repeatedMatchId = _matchUseCase.StartMatch(_startContext);

            Assert.Multiple(() =>
            {
                Assert.That(repeatedMatchId, Is.EqualTo(originalMatchId));
                Assert.That(_deckDealer.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                    == nameof(IMissionDeckDealer.CreateMissionDeal)), Is.EqualTo(1));
            });
        }

        [Test]
        public void ProcessObjectiveDraftAction_InitialObjective_AcceptsAndStartsPlayingPhase()
        {
            PrepareFirstTurn();

            Assert.Multiple(() =>
            {
                Assert.That(_draftDecision.IsAccepted, Is.True);
                Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
            });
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
        public void PlayCard_RepeatedSubmission_IsIdempotentAcrossStateAndHand()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();

            CardPlayDecision repeatedDecision = _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.Multiple(() =>
            {
                Assert.That(repeatedDecision.IsAccepted, Is.True);
                Assert.That(repeatedDecision.CommittedMatchStateVersion,
                    Is.EqualTo(scenario.FirstDecision.CommittedMatchStateVersion));
                Assert.That(_matchState.MatchStateVersion, Is.EqualTo(scenario.Snapshot.MatchStateVersion + 1));
                Assert.That(_matchState.CurrentTrickCardPlays.Count, Is.EqualTo(1));
                Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, scenario.PlayerId).OwnHandCardIds.Length,
                    Is.EqualTo(scenario.Snapshot.OwnHandCardIds.Length - 1));
            });
        }

        [Test]
        public void PlayCard_ReusedIdentityWithDifferentCard_RejectsAlteredRequest()
        {
            CommittedPlayScenario scenario = CreateCommittedPlay();
            _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);
            scenario.Submission.CardId = scenario.Snapshot.OwnHandCardIds[1];

            CardPlayDecision alteredDecision = _matchUseCase.PlayCard(scenario.Submission, scenario.PlayerId);

            Assert.That(alteredDecision.RejectionReason, Is.EqualTo(MatchRejectionReason.SubmissionIdentityReused));
        }

        [Test]
        public void PlayCard_ForgedCard_RejectsWithoutMutatingStateOrTable()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            submission.CardId = -1;

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, snapshot.CurrentTurnPlayerUserId);

            Assert.Multiple(() =>
            {
                Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.CardNotInHand));
                Assert.That(_matchState.MatchStateVersion, Is.EqualTo(snapshot.MatchStateVersion));
                Assert.That(_matchState.CurrentTrickCardPlays, Is.Empty);
            });
        }

        private void StartTestMatch(int participantCount)
        {
            _matchState = null;
            IMatchStateStore stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(TestLobbyCode,
                Arg.Any<Func<MatchState>>()).Returns(call => _matchState ?? (_matchState = call
                .ArgAt<Func<MatchState>>(1)()));
            stateStore.FindMatch(TestLobbyCode).Returns(_ => _matchState);
            _deckDealer = Substitute.For<IMissionDeckDealer>();
            _deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(call
                => MissionObjectiveDealRuleSet.DrawObjectives(call.Arg<MissionDefinition>(), new Random(173)));
            _deckDealer.CreateMissionDeal(participantCount).Returns(_ => DeckDealRuleSet.DealCards(DeckRuleSet
                .CreateStandardDeck(), participantCount));
            _matchUseCase = new MatchUseCase(stateStore, _deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = Substitute.For<IMatchClock>(),
                ParticipantPresence = Substitute.For<IMatchParticipantPresence>(),
                Logger = NullLoggerService.Instance
            });
            _startContext = new MatchStartContext

            {
                LobbyCode = TestLobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = 5,
                ParticipantUserIds = Enumerable.Range(101, participantCount).ToArray()
            };
            _matchUseCase.StartMatch(_startContext);
        }

        private PlayerMatchSnapshot PrepareFirstTurn()
        {
            StartTestMatch(3);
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
                CardId = snapshot.OwnHandCardIds[0]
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
