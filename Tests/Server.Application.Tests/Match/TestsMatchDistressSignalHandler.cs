using System;
using System.Collections.Generic;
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
    public sealed class TestsMatchDistressSignalHandler
    {
        private const string LobbyCode = "DST08";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string OversizedLobbyCode = "ABCDEFGHIJKLMNOPQ";

        private const int ThreePlayers = 3;
        private const int DefaultTargetMissions = 5;
        private const int FirstSeat = 0;
        private const int SecondSeat = 1;
        private const int ThirdSeat = 2;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int OutsiderUserId = 999;

        private const int WrongAttemptId = 99;
        private const int SecondArgIndex = 1;
        private const int ThreePlayerTotalTricks = 13;
        private const int InvalidActionValue = 99;
        private const int ExpectedIncrementedAttemptNumber = 2;

        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int DiamondNineCardId = 9;
        private const int ClubTwoCardId = 11;
        private const int ClubEightCardId = 17;
        private const int HeartFourCardId = 22;
        private const int SpecialRocketFourCardId = 40;

        private MatchState _matchState;
        private MatchUseCase _matchUseCase;

        [Test]
        public void SubmitDistressSignal_NullRequest_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(null, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_OversizedLobbyCode_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage) with
            {
                LobbyCode = OversizedLobbyCode
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_UnknownLobbyCode_ReturnsMatchUnavailable()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage) with
            {
                LobbyCode = UnknownLobbyCode
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.MatchUnavailable));
        }

        [Test]
        public void SubmitDistressSignal_OutsiderParticipant_ReturnsParticipantNotAllowed()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, OutsiderUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitDistressSignal_WrongMatchId_ReturnsParticipantNotAllowed()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage) with
            {
                MatchId = Guid.NewGuid()
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitDistressSignal_NoneActionType_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.None);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_UndefinedActionType_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest((DistressSignalActionType)InvalidActionValue);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_WrongMissionAttemptId_ReturnsWrongMissionAttempt()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage) with
            {
                MissionAttemptId = WrongAttemptId
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.WrongMissionAttempt));
        }

        [Test]
        public void SubmitDistressSignal_FinishedPhase_ReturnsMissionAttemptFinished()
        {
            StartPlayingPhaseMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Failed
            });
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.MissionAttemptFinished));
        }

        [Test]
        public void SubmitDistressSignal_ObjectiveDraftingPhase_ReturnsMissionPreparationRequired()
        {
            StartControlledMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.MissionPreparationRequired));
        }

        [Test]
        public void SubmitDistressSignal_AlreadyUsedDistressSignal_ReturnsDistressAlreadyUsed()
        {
            StartPlayingPhaseMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                HasUsedDistressSignal = true
            });
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.DistressAlreadyUsed));
        }

        [Test]
        public void SubmitDistressSignal_SecondTrickStarted_ReturnsTrickAlreadyStarted()
        {
            StartPlayingPhaseMatch();
            CompleteFirstTrick();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.TrickAlreadyStarted));
        }

        [Test]
        public void SubmitDistressSignal_CardPlayedInFirstTrick_ReturnsTrickAlreadyStarted()
        {
            StartPlayingPhaseMatch();
            _matchState.CurrentTrickCardPlays.Add(new MatchCardPlay
            {
                PlayerUserId = FirstUserId,
                CardId = DiamondOneCardId
            });
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.TrickAlreadyStarted));
        }

        [Test]
        public void SubmitDistressSignal_RadioAlreadyCommunicated_ReturnsRadioAlreadyUsed()
        {
            StartPlayingPhaseMatch();
            _matchUseCase.SubmitRadioCommunication(new RadioCommunicationRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                RadioCommunicationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                CardId = DiamondFiveCardId,
                SelectedMarker = RadioPublicMarker.Highest
            }, FirstUserId);
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.RadioAlreadyUsed));
        }

        [Test]
        public void SubmitDistressSignal_ProposeUsageNotAccepted_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage) with
            {
                IsVoteAccepted = false
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_ProposeUsageWhenIdle_TransitionsToVotingToUse()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(_matchState.DistressStep, Is.EqualTo(DistressSignalStep.VotingToUse));
        }

        [Test]
        public void SubmitDistressSignal_ProposeUsageWhenAlreadyActive_ReturnsInvalidStepTransition()
        {
            StartPlayingPhaseMatch();
            _matchUseCase.SubmitDistressSignal(CreateDistressRequest(DistressSignalActionType.ProposeUsage),
                FirstUserId);
            DistressSignalRequest duplicateProposal = CreateDistressRequest(DistressSignalActionType.ProposeUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(duplicateProposal, SecondUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidStepTransition));
        }

        [Test]
        public void SubmitDistressSignal_VoteUsageWhenIdle_ReturnsInvalidStepTransition()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.VoteUsage);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidStepTransition));
        }

        [Test]
        public void SubmitDistressSignal_VoteUsageRejectedByPlayer_ResetsAndMarksRejected()
        {
            StartPlayingPhaseMatch();
            _matchUseCase.SubmitDistressSignal(CreateDistressRequest(DistressSignalActionType.ProposeUsage),
                FirstUserId);
            DistressSignalRequest rejectVote = CreateDistressRequest(DistressSignalActionType.VoteUsage) with
            {
                IsVoteAccepted = false
            };

            _matchUseCase.SubmitDistressSignal(rejectVote, SecondUserId);

            Assert.That(_matchState.DistressStep == DistressSignalStep.None && _matchState.HasDistressBeenRejected,
                Is.True);
        }

        [Test]
        public void SubmitDistressSignal_VoteUsageUnanimous_TransitionsToVotingDirection()
        {
            StartPlayingPhaseMatch();
            AdvanceToVotingDirection();

            DistressSignalStep step = _matchState.DistressStep;

            Assert.That(step, Is.EqualTo(DistressSignalStep.VotingDirection));
        }

        [Test]
        public void SubmitDistressSignal_VoteDirectionWithNoneDirection_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            AdvanceToVotingDirection();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.VoteDirection) with
            {
                SelectedDirection = PassDirection.None
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_VoteDirectionWhenIdle_ReturnsInvalidStepTransition()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.VoteDirection) with
            {
                SelectedDirection = PassDirection.Left
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidStepTransition));
        }

        [Test]
        public void SubmitDistressSignal_VoteDirectionSplitBetweenLeftAndRight_ResetsAndMarksRejected()
        {
            StartPlayingPhaseMatch();
            AdvanceToVotingDirection();
            DistressSignalRequest leftVote = CreateDistressRequest(DistressSignalActionType.VoteDirection) with
            {
                SelectedDirection = PassDirection.Left
            };
            DistressSignalRequest rightVote = CreateDistressRequest(DistressSignalActionType.VoteDirection) with
            {
                SelectedDirection = PassDirection.Right
            };
            _matchUseCase.SubmitDistressSignal(leftVote, FirstUserId);
            _matchUseCase.SubmitDistressSignal(leftVote, SecondUserId);

            _matchUseCase.SubmitDistressSignal(rightVote, ThirdUserId);

            Assert.That(_matchState.DistressStep == DistressSignalStep.None && _matchState.HasDistressBeenRejected,
                Is.True);
        }

        [Test]
        public void SubmitDistressSignal_VoteDirectionUnanimousRight_TransitionsToSelectingCardWithRight()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Right);

            bool hasAgreedRight = _matchState.DistressStep == DistressSignalStep.SelectingCard &&
                _matchState.DistressAgreedDirection == PassDirection.Right;

            Assert.That(hasAgreedRight, Is.True);
        }

        [Test]
        public void SubmitDistressSignal_SubmitPassCardNotAccepted_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Left);
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.SubmitPassCard) with
            {
                CardIdToPass = DiamondOneCardId,
                IsVoteAccepted = false
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_SubmitPassCardWhenNotSelectingCard_ReturnsInvalidStepTransition()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.SubmitPassCard) with
            {
                CardIdToPass = DiamondOneCardId
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidStepTransition));
        }

        [Test]
        public void SubmitDistressSignal_SubmitPassCardNotInHand_ReturnsCardNotInHand()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Left);
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.SubmitPassCard) with
            {
                CardIdToPass = HeartFourCardId
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.CardNotInHand));
        }

        [Test]
        public void SubmitDistressSignal_SubmitPassCardSpecialCard_ReturnsSpecialCardNotAllowed()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Left);
            DistressSignalRequest request = CreateDistressRequest(DistressSignalActionType.SubmitPassCard) with
            {
                CardIdToPass = SpecialRocketFourCardId
            };

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.SpecialCardNotAllowed));
        }

        [Test]
        public void SubmitDistressSignal_AllPlayersSubmitValidPassCardsLeft_ExecutesExchangeAndMarksUsed()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Left);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(DiamondOneCardId), FirstUserId);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(ClubTwoCardId), SecondUserId);

            DistressSignalCommit finalCommit = _matchUseCase.SubmitDistressSignal(
                CreatePassCardRequest(HeartFourCardId), ThirdUserId);

            Assert.That(finalCommit.IsExecuted && _matchState.MissionAttempt.HasUsedDistressSignal, Is.True);
        }

        [Test]
        public void SubmitDistressSignal_AllPlayersSubmitValidPassCardsLeft_TransfersPassedCardsBetweenHands()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Left);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(DiamondOneCardId), FirstUserId);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(ClubTwoCardId), SecondUserId);

            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(HeartFourCardId), ThirdUserId);

            Assert.That(_matchState.PlayerHandCardIdsBySeat[FirstSeat].Contains(HeartFourCardId) &&
                _matchState.PlayerHandCardIdsBySeat[SecondSeat].Contains(DiamondOneCardId) &&
                _matchState.PlayerHandCardIdsBySeat[ThirdSeat].Contains(ClubTwoCardId), Is.True);
        }

        [Test]
        public void SubmitDistressSignal_AllPlayersSubmitValidPassCards_IncrementsAttemptNumber()
        {
            StartPlayingPhaseMatch();
            AdvanceToSelectingCard(PassDirection.Left);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(DiamondOneCardId), FirstUserId);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(ClubTwoCardId), SecondUserId);

            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(HeartFourCardId), ThirdUserId);

            Assert.That(_matchState.MissionAttempt.AttemptNumber, Is.EqualTo(ExpectedIncrementedAttemptNumber));
        }

        [Test]
        public void SubmitDistressSignal_PenaltyAlreadyAppliedInMission_DoesNotIncrementAttemptNumberAgain()
        {
            StartPlayingPhaseMatch();
            _matchState.MarkDistressPenaltyApplied();
            int initialAttemptNumber = _matchState.MissionAttempt.AttemptNumber;
            AdvanceToSelectingCard(PassDirection.Left);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(DiamondOneCardId), FirstUserId);
            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(ClubTwoCardId), SecondUserId);

            _matchUseCase.SubmitDistressSignal(CreatePassCardRequest(HeartFourCardId), ThirdUserId);

            Assert.That(_matchState.MissionAttempt.AttemptNumber, Is.EqualTo(initialAttemptNumber));
        }

        [Test]
        public void SubmitDistressSignal_CancelProposalWhileActive_ResetsAndMarksRejected()
        {
            StartPlayingPhaseMatch();
            _matchUseCase.SubmitDistressSignal(CreateDistressRequest(DistressSignalActionType.ProposeUsage),
                FirstUserId);
            DistressSignalRequest cancelRequest = CreateDistressRequest(DistressSignalActionType.CancelProposal);

            _matchUseCase.SubmitDistressSignal(cancelRequest, SecondUserId);

            Assert.That(_matchState.DistressStep == DistressSignalStep.None && _matchState.HasDistressBeenRejected,
                Is.True);
        }

        [Test]
        public void SubmitDistressSignal_CancelProposalWhenIdle_ReturnsInvalidStepTransition()
        {
            StartPlayingPhaseMatch();
            DistressSignalRequest cancelRequest = CreateDistressRequest(DistressSignalActionType.CancelProposal);

            DistressSignalCommit commit = _matchUseCase.SubmitDistressSignal(cancelRequest, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DistressSignalRejection.InvalidStepTransition));
        }

        private void StartControlledMatch()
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
                    new[]
                    {
                        DeckRuleSet.GetCardById(DiamondOneCardId),
                        DeckRuleSet.GetCardById(DiamondFiveCardId),
                        DeckRuleSet.GetCardById(SpecialRocketFourCardId)
                    },
                    new[] { DeckRuleSet.GetCardById(DiamondNineCardId), DeckRuleSet.GetCardById(ClubTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubEightCardId), DeckRuleSet.GetCardById(HeartFourCardId) }
                }
            });
            deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = DiamondOneCardId, IsRevealed = true }
            });
            _matchUseCase = new MatchUseCase(stateStore, deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = Substitute.For<IMatchClock>(),
                IdentifierGenerator = new SequentialIdentifierGenerator(),
                ParticipantPresence = Substitute.For<IMatchParticipantPresence>(),
                ExperienceRepository = Substitute.For<IExperienceRepository>(),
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

        private void StartPlayingPhaseMatch()
        {
            StartControlledMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PlayingTricks
            });
        }

        private void AdvanceToVotingDirection()
        {
            _matchUseCase.SubmitDistressSignal(CreateDistressRequest(DistressSignalActionType.ProposeUsage),
                FirstUserId);
            _matchUseCase.SubmitDistressSignal(CreateDistressRequest(DistressSignalActionType.VoteUsage), SecondUserId);
            _matchUseCase.SubmitDistressSignal(CreateDistressRequest(DistressSignalActionType.VoteUsage), ThirdUserId);
        }

        private void AdvanceToSelectingCard(PassDirection direction)
        {
            AdvanceToVotingDirection();
            DistressSignalRequest directionRequest = CreateDistressRequest(DistressSignalActionType.VoteDirection) with
            {
                SelectedDirection = direction
            };
            _matchUseCase.SubmitDistressSignal(directionRequest, FirstUserId);
            _matchUseCase.SubmitDistressSignal(directionRequest, SecondUserId);
            _matchUseCase.SubmitDistressSignal(directionRequest, ThirdUserId);
        }

        private DistressSignalRequest CreateDistressRequest(DistressSignalActionType actionType)
        {
            return new DistressSignalRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                ActionType = actionType,
                IsVoteAccepted = true
            };
        }

        private DistressSignalRequest CreatePassCardRequest(int cardId)
        {
            return CreateDistressRequest(DistressSignalActionType.SubmitPassCard) with
            {
                CardIdToPass = cardId
            };
        }

        private void CompleteFirstTrick()
        {
            _matchUseCase.PlayCard(CreateCardPlaySubmission(DiamondFiveCardId), FirstUserId);
            _matchUseCase.PlayCard(CreateCardPlaySubmission(DiamondNineCardId), SecondUserId);
            _matchUseCase.PlayCard(CreateCardPlaySubmission(ClubEightCardId), ThirdUserId);
        }

        private CardPlaySubmission CreateCardPlaySubmission(int cardId)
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
