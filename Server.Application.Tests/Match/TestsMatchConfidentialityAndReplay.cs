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
    public sealed class TestsMatchConfidentialityAndReplay
    {
        private const string TestLobbyCode = "TEST1";
        private MatchUseCase _matchUseCase;
        private MatchState _matchState;
        private IMissionDeckDealer _deckDealer;
        private MatchStartContext _startContext;

        private void StartTestMatch(int participantCount)
        {
            _matchState = null;
            var stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(TestLobbyCode, Arg.Any<Func<MatchState>>()).Returns(call =>
                _matchState ?? (_matchState = call.ArgAt<Func<MatchState>>(1)()));
            stateStore.FindMatch(TestLobbyCode).Returns(_ => _matchState);
            _deckDealer = Substitute.For<IMissionDeckDealer>();
            _deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(call =>
                MissionObjectiveDealRules.DrawObjectives(call.Arg<MissionDefinition>(), new Random(173)));
            _deckDealer.CreateMissionDeal(participantCount).Returns(_ =>
                DeckDealRules.DealCards(DeckRules.CreateStandardDeck(), participantCount));
            _matchUseCase = new MatchUseCase(stateStore, _deckDealer, new MatchExecutionDependencies
            {
                MatchClock = Substitute.For<IMatchClock>(),
                ParticipantPresence = Substitute.For<IMatchParticipantPresence>(), Logger = NullLoggerService.Instance
            });
            _startContext = new MatchStartContext
            {
                LobbyCode = TestLobbyCode, LobbyInstanceId = Guid.NewGuid(), TargetMissionCount = 5,
                ParticipantUserIds = Enumerable.Range(101, participantCount).ToArray()
            };
            _matchUseCase.StartMatch(_startContext);
        }

        [TestCase(3)]
        [TestCase(4)]
        public void Snapshot_EachPlayerReceivesOnlyOwnHandAndDetachedArrays(int participantCount)
        {
            StartTestMatch(participantCount);
            int[] participantIds = _startContext.ParticipantUserIds;
            PlayerMatchSnapshot[] snapshots = participantIds.Select(id =>
                _matchUseCase.GetPlayerMatch(TestLobbyCode, id)).ToArray();
            Assert.That(snapshots.SelectMany(snapshot => snapshot.OwnHandCardIds).Distinct().Count(), Is.EqualTo(40));
            Assert.That(snapshots.SelectMany(snapshot => snapshot.OwnHandCardIds).Count(), Is.EqualTo(40));
            for (int seat = 0; seat < participantCount; seat++)
            {
                Assert.That(snapshots[seat].OwnHandCardIds, Is.EquivalentTo(_matchState.PlayerHandCardIdsBySeat[seat]));
                Assert.That(snapshots[seat].RemainingHandCardCounts,
                    Is.EqualTo(_matchState.PlayerHandCardIdsBySeat.Select(hand => hand.Count)));
            }
            snapshots[0].OwnHandCardIds[0] = -999;
            snapshots[0].ParticipantUserIds[0] = -999;
            Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, participantIds[0]).OwnHandCardIds,
                Does.Not.Contain(-999));
            Assert.That(_matchState.ParticipantUserIds, Does.Not.Contain(-999));
            Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, 9999), Is.Null);
        }

        [TestCase(3)]
        [TestCase(4)]
        public void StartMatch_RepeatedStart_DoesNotDealAgain(int participantCount)
        {
            StartTestMatch(participantCount);
            Guid originalMatchId = _matchState.MatchId;
            Assert.That(_matchUseCase.StartMatch(_startContext), Is.EqualTo(originalMatchId));
            _deckDealer.Received(1).CreateMissionDeal(participantCount);
        }

        private PlayerMatchSnapshot PrepareFirstTurn()
        {
            StartTestMatch(3);
            int draftingPlayerId = _matchState.ParticipantUserIds[_matchState.MissionCaptainSeat];
            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(TestLobbyCode, draftingPlayerId);
            ObjectiveDraftDecision decision = _matchUseCase.ProcessObjectiveDraftAction(new ObjectiveDraftSubmission
            {
                LobbyCode = TestLobbyCode, MatchId = snapshot.MatchId,
                MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                ObjectiveDraftSubmissionId = snapshot.MissionPreparation.AvailableObjectiveDraftSubmissionId.Value,
                ExpectedMatchStateVersion = snapshot.MatchStateVersion,
                ObjectiveDraftAction = ObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = snapshot.MissionPreparation.Objectives.Single().MissionObjectiveId
            }, draftingPlayerId);
            Assert.That(decision.IsAccepted, Is.True);
            Assert.That(_matchState.MissionAttempt.Phase, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
            return _matchUseCase.GetPlayerMatch(TestLobbyCode,
                _matchState.ParticipantUserIds[_matchState.CurrentTurnPlayerSeat]);
        }

        private static CardPlaySubmission CreateSubmission(PlayerMatchSnapshot snapshot)
        {
            return new CardPlaySubmission
            {
                LobbyCode = TestLobbyCode, MatchId = snapshot.MatchId,
                MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                CardPlaySubmissionId = Guid.NewGuid(), ExpectedMatchStateVersion = snapshot.MatchStateVersion,
                CardId = snapshot.OwnHandCardIds[0]
            };
        }

        [Test]
        public void PlayCard_RepeatedSubmission_CommitsExactlyOnce()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            int playerId = snapshot.CurrentTurnPlayerUserId;
            CardPlayDecision firstDecision = _matchUseCase.PlayCard(submission, playerId);
            CardPlayDecision repeatedDecision = _matchUseCase.PlayCard(submission, playerId);
            Assert.That(firstDecision.IsAccepted, Is.True);
            Assert.That(repeatedDecision.IsAccepted, Is.True);
            Assert.That(repeatedDecision.CommittedMatchStateVersion,
                Is.EqualTo(firstDecision.CommittedMatchStateVersion));
            Assert.That(_matchState.MatchStateVersion, Is.EqualTo(snapshot.MatchStateVersion + 1));
            Assert.That(_matchState.CurrentTrickCardPlays.Count, Is.EqualTo(1));
            Assert.That(_matchUseCase.GetPlayerMatch(TestLobbyCode, playerId).OwnHandCardIds.Length,
                Is.EqualTo(snapshot.OwnHandCardIds.Length - 1));
            submission.CardId = snapshot.OwnHandCardIds[1];
            Assert.That(_matchUseCase.PlayCard(submission, playerId).RejectionReason,
                Is.EqualTo(MatchRejectionReason.SubmissionIdentityReused));
        }

        [Test]
        public void PlayCard_ForgedCard_DoesNotMutateAuthoritativeHand()
        {
            PlayerMatchSnapshot snapshot = PrepareFirstTurn();
            CardPlaySubmission submission = CreateSubmission(snapshot);
            submission.CardId = -1;
            CardPlayDecision decision = _matchUseCase.PlayCard(submission, snapshot.CurrentTurnPlayerUserId);
            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.CardNotInHand));
            Assert.That(_matchState.MatchStateVersion, Is.EqualTo(snapshot.MatchStateVersion));
            Assert.That(_matchState.CurrentTrickCardPlays, Is.Empty);
        }
    }
}
