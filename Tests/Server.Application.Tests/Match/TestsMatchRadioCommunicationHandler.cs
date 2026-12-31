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
    public sealed class TestsMatchRadioCommunicationHandler
    {
        private const string LobbyCode = "RAD08";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string OversizedLobbyCode = "ABCDEFGHIJKLMNOPQ";

        private const int ThreePlayers = 3;
        private const int DefaultTargetMissions = 10;
        private const int InterferenceMissionNumber = 6;
        private const int DisruptedMissionNumber = 18;
        private const int FirstSeat = 0;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int OutsiderUserId = 999;

        private const int WrongAttemptId = 99;
        private const int SecondArgIndex = 1;
        private const int VersionOffsetOne = 1;
        private const int ThreePlayerTotalTricks = 13;
        private const int MaximumRadioRequestsPerSecond = 4;
        private const int RequestsBeforeLastAllowed = MaximumRadioRequestsPerSecond - 1;
        private const int ZeroIndex = 0;
        private const int InvalidMarkerValue = 99;

        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int DiamondNineCardId = 9;
        private const int ClubTwoCardId = 11;
        private const int ClubEightCardId = 17;
        private const int HeartFourCardId = 22;
        private const int SpecialRocketFourCardId = 40;
        private const long NextWindowMilliseconds = 1000;

        private MatchState _matchState;
        private IMatchClock _matchClock;
        private MatchUseCase _matchUseCase;

        [Test]
        public void SubmitRadioCommunication_NullRequest_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(null, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_OversizedLobbyCode_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest) with
            {
                LobbyCode = OversizedLobbyCode
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_UnknownLobbyCode_ReturnsMatchUnavailable()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest) with
            {
                LobbyCode = UnknownLobbyCode
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.MatchUnavailable));
        }

        [Test]
        public void SubmitRadioCommunication_OutsiderParticipant_ReturnsParticipantNotAllowed()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, OutsiderUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitRadioCommunication_WrongMatchId_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest) with
            {
                MatchId = Guid.NewGuid()
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_EmptySubmissionId_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest) with
            {
                RadioCommunicationSubmissionId = Guid.Empty
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_NoneMarker_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.None);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_UndefinedMarker_ReturnsInvalidSubmission()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId,
                (RadioPublicMarker)InvalidMarkerValue);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitRadioCommunication_WrongMissionAttemptId_ReturnsWrongMissionAttempt()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest) with
            {
                MissionAttemptId = WrongAttemptId
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.WrongMissionAttempt));
        }

        [Test]
        public void SubmitRadioCommunication_LastAllowedRequest_AcceptsRequest()
        {
            StartPlayingPhaseMatch();
            ConsumeRequests(RequestsBeforeLastAllowed);
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.None));
        }

        [Test]
        public void SubmitRadioCommunication_ExceedingRateLimit_ReturnsRequestLimitReached()
        {
            StartPlayingPhaseMatch();
            ConsumeRequests(MaximumRadioRequestsPerSecond);
            RadioCommunicationRequest excessRequest = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(excessRequest, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.RequestLimitReached));
        }

        [Test]
        public void SubmitRadioCommunication_NextRequestWindow_AcceptsRequest()
        {
            StartPlayingPhaseMatch();
            ConsumeRequests(MaximumRadioRequestsPerSecond);
            _matchClock.GetTimestampMilliseconds().Returns(NextWindowMilliseconds);
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.None));
        }

        [Test]
        public void SubmitRadioCommunication_ObjectiveDraftingPhase_ReturnsMissionPreparationRequired()
        {
            StartControlledMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.MissionPreparationRequired));
        }

        [Test]
        public void SubmitRadioCommunication_FinishedPhase_ReturnsMissionAttemptFinished()
        {
            StartPlayingPhaseMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Succeeded
            });
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.MissionAttemptFinished));
        }

        [Test]
        public void SubmitRadioCommunication_StaleMatchStateVersion_ReturnsStaleMatchState()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest) with
            {
                ExpectedMatchStateVersion = _matchState.MatchStateVersion + VersionOffsetOne
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.StaleMatchState));
        }

        [Test]
        public void SubmitRadioCommunication_CardNotInHand_ReturnsCardNotInHand()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondNineCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.CardNotInHand));
        }

        [Test]
        public void SubmitRadioCommunication_SpecialCardInHand_ReturnsSpecialCardNotAllowed()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(SpecialRocketFourCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.SpecialCardNotAllowed));
        }

        [Test]
        public void SubmitRadioCommunication_ActiveTrickInProgress_ReturnsCannotCommunicateDuringActiveTrick()
        {
            StartPlayingPhaseMatch();
            _matchState.CurrentTrickCardPlays.Add(new MatchCardPlay
            {
                PlayerUserId = FirstUserId,
                CardId = DiamondOneCardId
            });
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.CannotCommunicateDuringActiveTrick));
        }

        [Test]
        public void SubmitRadioCommunication_InvalidTokenPositionForCard_ReturnsInvalidTokenPositionForCard()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Lowest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.InvalidTokenPositionForCard));
        }

        [Test]
        public void SubmitRadioCommunication_SilencedByCaptain_ReturnsSilencedByCaptain()
        {
            StartPlayingPhaseMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                RoleConfig = new MissionRoleConfiguration { SilencedPlayerSeat = FirstSeat }
            });
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.SilencedByCaptain));
        }

        [Test]
        public void SubmitRadioCommunication_DisruptedMissionBeforeAllowedTrick_ReturnsDisruptedUntilTrick()
        {
            StartPlayingPhaseMatch(DisruptedMissionNumber);
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.DisruptedUntilTrick));
        }

        [Test]
        public void SubmitRadioCommunication_SecondCommunicationBySamePlayer_ReturnsAlreadyCommunicatedThisAttempt()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest firstRequest = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);
            _matchUseCase.SubmitRadioCommunication(firstRequest, FirstUserId);
            RadioCommunicationRequest secondRequest = CreateRadioRequest(DiamondOneCardId, RadioPublicMarker.Lowest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(secondRequest, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.AlreadyCommunicatedThisAttempt));
        }

        [Test]
        public void SubmitRadioCommunication_ValidHighestCardInStandardMission_CommitsStateChange()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(commit.HasStateChanged, Is.True);
        }

        [Test]
        public void SubmitRadioCommunication_ValidOnlyCardInStandardMission_StoresOnlyPublicMarker()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(ClubTwoCardId, RadioPublicMarker.Only);

            _matchUseCase.SubmitRadioCommunication(request, SecondUserId);

            Assert.That(_matchState.RadioCommunicationsByParticipantUserId[SecondUserId].ResolvedPublicMarker,
                Is.EqualTo(RadioPublicMarker.Only));
        }

        [Test]
        public void SubmitRadioCommunication_InterferenceMission_ResolvesHiddenPublicMarker()
        {
            StartPlayingPhaseMatch(InterferenceMissionNumber);
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Hidden);

            _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(_matchState.RadioCommunicationsByParticipantUserId[FirstUserId].ResolvedPublicMarker,
                Is.EqualTo(RadioPublicMarker.Hidden));
        }

        [Test]
        public void SubmitRadioCommunication_IdenticalRepeatSubmission_ReplaysCommittedVersionWithoutStateChange()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest request = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);
            RadioCommunicationCommit firstCommit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            RadioCommunicationCommit replayCommit = _matchUseCase.SubmitRadioCommunication(request, FirstUserId);

            Assert.That(replayCommit.CommittedMatchStateVersion == firstCommit.CommittedMatchStateVersion &&
                !replayCommit.HasStateChanged && replayCommit.Rejection == RadioCommunicationRejection.None,
                Is.True);
        }

        [Test]
        public void SubmitRadioCommunication_ReusedSubmissionIdWithDifferentCard_ReturnsSubmissionIdentityReused()
        {
            StartPlayingPhaseMatch();
            RadioCommunicationRequest firstRequest = CreateRadioRequest(DiamondFiveCardId, RadioPublicMarker.Highest);
            _matchUseCase.SubmitRadioCommunication(firstRequest, FirstUserId);
            RadioCommunicationRequest alteredRequest = firstRequest with
            {
                CardId = DiamondOneCardId,
                SelectedMarker = RadioPublicMarker.Lowest
            };

            RadioCommunicationCommit commit = _matchUseCase.SubmitRadioCommunication(alteredRequest, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(RadioCommunicationRejection.SubmissionIdentityReused));
        }

        private void ConsumeRequests(int requestCount)
        {
            for (int requestIndex = ZeroIndex; requestIndex < requestCount; requestIndex++)
            {
                RadioCommunicationRequest staleRequest = CreateRadioRequest(DiamondFiveCardId,
                    RadioPublicMarker.Highest) with
                {
                    ExpectedMatchStateVersion = _matchState.MatchStateVersion + VersionOffsetOne
                };
                _matchUseCase.SubmitRadioCommunication(staleRequest, FirstUserId);
            }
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
            _matchClock = Substitute.For<IMatchClock>();
            _matchUseCase = new MatchUseCase(stateStore, deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = _matchClock,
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

        private void StartPlayingPhaseMatch(int missionNumber = MissionCatalog.MinimumMissionNumber)
        {
            StartControlledMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                MissionNumber = missionNumber,
                Phase = MissionAttemptPhase.PlayingTricks
            });
        }

        private RadioCommunicationRequest CreateRadioRequest(int cardId, RadioPublicMarker selectedMarker)
        {
            return new RadioCommunicationRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                RadioCommunicationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                CardId = cardId,
                SelectedMarker = selectedMarker
            };
        }
    }
}
