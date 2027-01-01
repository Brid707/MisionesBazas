using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchCoreAndPlayValidation
    {
        private const string LobbyCode = "MCH07";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string MatchIdentityConflictMessage = "MatchIdentityConflict";

        private const int ThreePlayers = 3;
        private const int DefaultTargetMissions = 5;
        private const int ConflictingTargetMissions = 10;
        private const int FirstSeat = 0;
        private const int SecondSeat = 1;
        private const int ThirdSeat = 2;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int GuestUserId = -7;
        private const int OutsiderUserId = 999;

        private const int WrongAttemptId = 99;
        private const int SecondArgIndex = 1;
        private const int VersionOffsetOne = 1;
        private const int SecondTrickNumber = 2;
        private const int OneTrickWon = 1;
        private const int InvalidCardId = 99;

        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int DiamondNineCardId = 9;
        private const int ClubTwoCardId = 11;
        private const int ClubEightCardId = 17;
        private const int HeartFourCardId = 22;

        private const int FirstMissionBaseXp = MissionExperiencePolicy.BaseMissionXp;
        private const int ThreePlayerTotalTricks = 13;
        private const int SinglePreparationLimit = 1;

        private MatchState _matchState;
        private IExperienceRepository _experienceRepository;
        private IMatchClock _matchClock;
        private IMatchParticipantPresence _participantPresence;
        private MatchUseCase _matchUseCase;
        private MatchStartContext _startContext;

        [Test]
        public void StartMatch_ConflictingTargetMissionCount_ThrowsInvalidOperationException()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });
            MatchStartContext conflictingContext = new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = _startContext.LobbyInstanceId,
                TargetMissionCount = ConflictingTargetMissions,
                ParticipantUserIds = _startContext.ParticipantUserIds
            };

            TestDelegate startConflicting = () => _matchUseCase.StartMatch(conflictingContext);

            Assert.That(startConflicting,
                Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(MatchIdentityConflictMessage));
        }

        [Test]
        public void StartMatch_ConflictingLobbyInstanceId_ThrowsInvalidOperationException()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });
            MatchStartContext conflictingContext = new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = DefaultTargetMissions,
                ParticipantUserIds = _startContext.ParticipantUserIds
            };

            TestDelegate startConflicting = () => _matchUseCase.StartMatch(conflictingContext);

            Assert.That(startConflicting, Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void PlayCard_NullSubmission_ReturnsMatchUnavailable()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });

            CardPlayDecision decision = _matchUseCase.PlayCard(null, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.MatchUnavailable));
        }

        [Test]
        public void PlayCard_UnknownLobbyCode_ReturnsMatchUnavailable()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);
            submission.LobbyCode = UnknownLobbyCode;

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.MatchUnavailable));
        }

        [Test]
        public void PlayCard_OutsiderParticipant_ReturnsParticipantNotAllowed()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, OutsiderUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.ParticipantNotAllowed));
        }

        [Test]
        public void PlayCard_EmptySubmissionId_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);
            submission.CardPlaySubmissionId = Guid.Empty;

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.InvalidSubmission));
        }

        [Test]
        public void PlayCard_WrongMatchId_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);
            submission.MatchId = Guid.NewGuid();

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.InvalidSubmission));
        }

        [Test]
        public void PlayCard_WrongMissionAttemptId_ReturnsWrongMissionAttempt()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);
            submission.MissionAttemptId = WrongAttemptId;

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.WrongMissionAttempt));
        }

        [Test]
        public void PlayCard_DuringObjectiveDraftingPhase_ReturnsMissionPreparationRequired()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.MissionPreparationRequired));
        }

        [Test]
        public void PlayCard_DuringFinishedPhase_ReturnsMissionAttemptFinished()
        {
            StartPlayingPhaseMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished
            });
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.MissionAttemptFinished));
        }

        [Test]
        public void PlayCard_WhileDistressSignalActive_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            _matchState.BeginDistressUsageVote(FirstUserId, FirstSeat);
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.InvalidSubmission));
        }

        [Test]
        public void PlayCard_WhenDealAlreadyCompleted_ReturnsDealCompleted()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId }, HeartFourCardId, OneTrickWon);
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PlayingTricks
            });
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondFiveCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PlayingTricks
            });
            CardPlaySubmission submission = CreatePlaySubmission(ClubTwoCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, SecondUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.DealCompleted));
        }

        [Test]
        public void PlayCard_StaleMatchStateVersion_ReturnsStaleMatchState()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondFiveCardId);
            submission.ExpectedMatchStateVersion = _matchState.MatchStateVersion + VersionOffsetOne;

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.StaleMatchState));
        }

        [Test]
        public void PlayCard_WrongTurnParticipant_ReturnsNotPlayerTurn()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(DiamondNineCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, SecondUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.NotPlayerTurn));
        }

        [Test]
        public void PlayCard_OutOfRangeCardId_ReturnsCardNotInHand()
        {
            StartPlayingPhaseMatch();
            CardPlaySubmission submission = CreatePlaySubmission(InvalidCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(submission, FirstUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.CardNotInHand));
        }

        [Test]
        public void PlayCard_OffSuitNormalCardWhileHoldingLeadSuit_ReturnsMustFollowLeadSuit()
        {
            StartPlayingPhaseMatch();
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondFiveCardId), FirstUserId);
            CardPlaySubmission offSuitSubmission = CreatePlaySubmission(ClubTwoCardId);

            CardPlayDecision decision = _matchUseCase.PlayCard(offSuitSubmission, SecondUserId);

            Assert.That(decision.RejectionReason, Is.EqualTo(MatchRejectionReason.MustFollowLeadSuit));
        }

        [Test]
        public void PlayCard_CompletingNonObjectiveTrick_AdvancesTrickNumberToTwo()
        {
            StartPlayingPhaseMatch(objectiveCardId: HeartFourCardId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondFiveCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);

            Assert.That(_matchState.CurrentTrickNumber, Is.EqualTo(SecondTrickNumber));
        }

        [Test]
        public void PlayCard_CompletingNonObjectiveTrick_AssignsNextTurnToTrickWinner()
        {
            StartPlayingPhaseMatch(objectiveCardId: HeartFourCardId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondFiveCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);

            Assert.That(_matchState.CurrentTurnPlayerSeat, Is.EqualTo(SecondSeat));
        }

        [Test]
        public void PlayCard_CompletingNonObjectiveTrick_IncrementsWinnerTrickCount()
        {
            StartPlayingPhaseMatch(objectiveCardId: HeartFourCardId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondFiveCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);

            Assert.That(_matchState.WonTrickCountsBySeat[SecondSeat], Is.EqualTo(OneTrickWon));
        }

        [Test]
        public void PlayCard_CapturingOnlyMissionObjective_TransitionsAttemptToSucceeded()
        {
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondOneCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);

            Assert.That(_matchState.MissionAttempt.Status, Is.EqualTo(MissionAttemptStatus.Succeeded));
        }

        [Test]
        public void PlayCard_SucceededMissionWithGuestParticipant_GrantsXpOnlyToRegisteredUsers()
        {
            MissionExperienceGrantRequest capturedGrant = null;
            StartPlayingPhaseMatch(new[] { FirstUserId, SecondUserId, GuestUserId }, DiamondOneCardId, SecondSeat);
            _experienceRepository.When(repository => repository.GrantMissionExperience(
                Arg.Any<MissionExperienceGrantRequest>()))
                .Do(callInfo => capturedGrant = callInfo.Arg<MissionExperienceGrantRequest>());
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondOneCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), GuestUserId);

            Assert.That(capturedGrant.EligibleUserIds, Is.EqualTo(new[] { FirstUserId, SecondUserId }));
        }

        [Test]
        public void PlayCard_SucceededMissionFirstAttempt_GrantsBaseMissionExperience()
        {
            MissionExperienceGrantRequest capturedGrant = null;
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);
            _experienceRepository.When(repository => repository.GrantMissionExperience(
                Arg.Any<MissionExperienceGrantRequest>()))
                .Do(callInfo => capturedGrant = callInfo.Arg<MissionExperienceGrantRequest>());
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondOneCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);

            Assert.That(capturedGrant.XpPerPlayer, Is.EqualTo(FirstMissionBaseXp));
        }

        [Test]
        public void PlayCard_ExperienceRepositoryThrowsInvalidOperation_StillAcceptsWinningPlay()
        {
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);
            _experienceRepository.When(repository => repository.GrantMissionExperience(
                Arg.Any<MissionExperienceGrantRequest>())).Throw<InvalidOperationException>();
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondOneCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);

            CardPlayDecision decision = _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);

            Assert.That(decision.IsAccepted, Is.True);
        }

        [Test]
        public void PlayCard_ExperienceStorageFails_WarnsParticipants()
        {
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);
            FailExperienceStorage(() => { });

            CompleteMission();

            Assert.That(ReadMissionEvaluation(ThirdUserId).HasExperienceStorageIssue, Is.True);
        }

        [Test]
        public void PlayCard_ExperienceSaved_DoesNotWarnParticipants()
        {
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);

            CompleteMission();

            Assert.That(ReadMissionEvaluation(FirstUserId).HasExperienceStorageIssue, Is.False);
        }

        [Test]
        public void PlayCard_ExperienceStorageFailsAfterNextMissionStarted_DoesNotWarnParticipants()
        {
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);
            FailExperienceStorage(StartNextMission);

            CompleteMission();

            Assert.That(ReadMissionEvaluation(FirstUserId).HasExperienceStorageIssue, Is.False);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_PreviousExperienceNotSaved_ClearsWarning()
        {
            StartPlayingPhaseMatch(objectiveCardId: DiamondOneCardId, objectiveAssignedSeat: SecondSeat);
            FailExperienceStorage(() => { });
            CompleteMission();

            StartNextMission();

            Assert.That(ReadMissionEvaluation(FirstUserId).HasExperienceStorageIssue, Is.False);
        }

        private void FailExperienceStorage(Action onStorageFailure)
        {
            _experienceRepository.When(
                repository => repository.GrantMissionExperience(Arg.Any<MissionExperienceGrantRequest>()))
                .Do(_ => ThrowStorageFailure(onStorageFailure));
        }

        private static void ThrowStorageFailure(Action onStorageFailure)
        {
            onStorageFailure();
            throw new InvalidOperationException();
        }

        private void CompleteMission()
        {
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondOneCardId), FirstUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(DiamondNineCardId), SecondUserId);
            _matchUseCase.PlayCard(CreatePlaySubmission(ClubEightCardId), ThirdUserId);
        }

        private void StartNextMission()
        {
            var fullPresence = new MatchParticipantPresence { MissingParticipantUserIds = Array.Empty<int>() };
            _participantPresence.ReadPresence(Arg.Any<MatchPresenceQuery>()).Returns(fullPresence);
            _participantPresence.IsPresenceConfirmed(Arg.Any<MatchPresenceQuery>()).Returns(true);
            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            _matchClock.GetTimestampMilliseconds().Returns(_matchState.MissionTransitionDeadlineMilliseconds);
            MissionTransitionWork transitionWork =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit).Single();
            _matchUseCase.ExecuteScheduledMissionTransition(transitionWork, CancellationToken.None);
        }

        private KeyValuePair<string, MatchState>[] ReadStoredMatches()
        {
            return new[] { new KeyValuePair<string, MatchState>(LobbyCode, _matchState) };
        }

        private MissionEvaluationSnapshot ReadMissionEvaluation(int participantUserId)
        {
            return _matchUseCase.GetPlayerMatch(LobbyCode, participantUserId).MissionEvaluation;
        }

        private void StartControlledMatch(int[] participantUserIds, int objectiveCardId = DiamondOneCardId,
            int totalTricksInMission = ThreePlayerTotalTricks)
        {
            _matchState = null;
            IMatchStateStore stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(LobbyCode, Arg.Any<Func<MatchState>>())
                .Returns(callInfo => _matchState ?? (_matchState = callInfo.ArgAt<Func<MatchState>>(SecondArgIndex)()));
            stateStore.FindMatch(LobbyCode).Returns(_ => _matchState);
            stateStore.GetMatches().Returns(_ => ReadStoredMatches());
            IMissionDeckDealer deckDealer = Substitute.For<IMissionDeckDealer>();
            deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = totalTricksInMission,
                HandsBySeat = new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(DiamondFiveCardId) },
                    new[] { DeckRuleSet.GetCardById(DiamondNineCardId), DeckRuleSet.GetCardById(ClubTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubEightCardId), DeckRuleSet.GetCardById(HeartFourCardId) }
                }
            });
            deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = objectiveCardId, IsRevealed = true }
            });
            _experienceRepository = Substitute.For<IExperienceRepository>();
            _matchClock = Substitute.For<IMatchClock>();
            _participantPresence = Substitute.For<IMatchParticipantPresence>();
            _matchUseCase = new MatchUseCase(stateStore, deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = _matchClock,
                IdentifierGenerator = new SequentialIdentifierGenerator(),
                ParticipantPresence = _participantPresence,
                ExperienceRepository = _experienceRepository,
                Logger = NullLoggerService.Instance
            });
            _startContext = new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = DefaultTargetMissions,
                ParticipantUserIds = participantUserIds
            };
            _matchUseCase.StartMatch(_startContext);
        }

        private void StartPlayingPhaseMatch(int[] participantUserIds = null, int objectiveCardId = DiamondOneCardId,
            int objectiveAssignedSeat = FirstSeat)
        {
            int[] participants = participantUserIds ?? new[] { FirstUserId, SecondUserId, ThirdUserId };
            StartControlledMatch(participants, objectiveCardId);
            MissionObjective[] assignedObjectives =
            {
                new MissionObjective
                {
                    CardId = objectiveCardId,
                    AssignedSeat = objectiveAssignedSeat,
                    IsRevealed = true
                }
            };
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Objectives = assignedObjectives,
                Phase = MissionAttemptPhase.PlayingTricks
            });
        }

        private CardPlaySubmission CreatePlaySubmission(int cardId)
        {
            return new CardPlaySubmission
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                CardPlaySubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                CardId = cardId
            };
        }
    }
}
