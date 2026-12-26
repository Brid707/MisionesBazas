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
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchDepartureHandler
    {
        private const string LobbyCode = "DEP09";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string WhitespaceLobbyCode = "   ";
        private const string OversizedLobbyCode = "ABCDEFGHIJKLMNOPQ";

        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int DefaultTargetMissions = 5;
        private const int FirstSeat = 0;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourthUserId = 104;
        private const int OutsiderUserId = 999;

        private const int SecondArgIndex = 1;
        private const int WrongAttemptId = 99;
        private const int VersionOffsetOne = 1;
        private const int SecondAttemptNumber = 2;
        private const int ThreePlayerTotalTricks = 13;
        private const int FourPlayerTotalTricks = 10;

        private const long InitialTimestampMilliseconds = 1000L;
        private const long GraceDeadlineMilliseconds = 61000L;

        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int DiamondNineCardId = 9;
        private const int ClubTwoCardId = 11;
        private const int ClubEightCardId = 17;
        private const int HeartFourCardId = 22;
        private const int SpadeThreeCardId = 30;
        private const int SpadeSevenCardId = 34;

        private MatchState _matchState;
        private IMatchStateStore _stateStore;
        private MatchUseCase _matchUseCase;
        private bool _hasRemovedMatch;

        [Test]
        public void LeaveMatch_WhitespaceLobbyCode_ReturnsUnprocessedOutcome()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(WhitespaceLobbyCode, FirstUserId);

            Assert.That(outcome.IsProcessed, Is.False);
        }

        [Test]
        public void LeaveMatch_OversizedLobbyCode_ReturnsUnprocessedOutcome()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(OversizedLobbyCode, FirstUserId);

            Assert.That(outcome.IsProcessed, Is.False);
        }

        [Test]
        public void LeaveMatch_UnknownLobbyCode_ReturnsUnprocessedOutcome()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(UnknownLobbyCode, FirstUserId);

            Assert.That(outcome.IsProcessed, Is.False);
        }

        [Test]
        public void LeaveMatch_OutsiderParticipant_ReturnsUnprocessedOutcome()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, OutsiderUserId);

            Assert.That(outcome.IsProcessed, Is.False);
        }

        [Test]
        public void LeaveMatch_AlreadyDepartedParticipant_ReturnsUnprocessedOutcome()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            MatchDepartureOutcome secondOutcome = _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            Assert.That(secondOutcome.IsProcessed, Is.False);
        }

        [Test]
        public void LeaveMatch_ThreePlayerActiveMatch_ReturnsToLobbyAndRemovesMatch()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, ThirdUserId);

            Assert.That(outcome.IsProcessed &&
                outcome.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby &&
                outcome.ShouldRemoveMatch && _hasRemovedMatch, Is.True);
        }

        [Test]
        public void LeaveMatch_FourPlayerActiveMatch_StartsVotingAndPausesByDisconnection()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            Assert.That(outcome.IsProcessed &&
                outcome.ResolutionStatus == MatchDepartureResolutionStatus.VotingResolution &&
                !outcome.ShouldRemoveMatch && _matchState.DepartureState.IsVotingActive &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PausedByDisconnection, Is.True);
        }

        [Test]
        public void LeaveMatch_FourPlayerActiveMatchWithActiveDistress_ResetsDistressState()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchState.BeginDistressUsageVote(FirstUserId, FirstSeat);

            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            Assert.That(_matchState.DistressStep, Is.EqualTo(DistressSignalStep.None));
        }

        [Test]
        public void LeaveMatch_SecondPlayerLeavesFourPlayerMatch_ReturnsToLobbyAndRemovesMatch()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, ThirdUserId);

            Assert.That(outcome.IsProcessed &&
                outcome.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby &&
                outcome.ShouldRemoveMatch && _hasRemovedMatch, Is.True);
        }

        [Test]
        public void LeaveMatch_FourPlayerDuringReconnectionPause_PreservesOriginalPhaseBeforePause()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PlayingTricks
            });
            _matchState.ReconnectionState.BeginGracePeriod(ThirdUserId, GraceDeadlineMilliseconds,
                MissionAttemptPhase.PlayingTricks);
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PausedByDisconnection
            });

            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            Assert.That(_matchState.DepartureState.PhaseBeforePause, Is.EqualTo(MissionAttemptPhase.PlayingTricks));
        }

        [Test]
        public void LeaveMatch_TerminatedCampaignCompletedWithRemainingPlayers_DoesNotRemoveMatch()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId },
                targetMissionCount: MissionCatalog.MinimumMissionNumber);
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Succeeded
            });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, FirstUserId);

            Assert.That(outcome.IsProcessed &&
                outcome.ResolutionStatus == MatchDepartureResolutionStatus.TerminatedMatchExit &&
                !outcome.ShouldRemoveMatch && !_hasRemovedMatch, Is.True);
        }

        [Test]
        public void LeaveMatch_TerminatedCampaignCompletedLastPlayer_RemovesMatch()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId },
                targetMissionCount: MissionCatalog.MinimumMissionNumber);
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Succeeded
            });
            _matchUseCase.LeaveMatch(LobbyCode, FirstUserId);
            _matchUseCase.LeaveMatch(LobbyCode, SecondUserId);

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, ThirdUserId);

            Assert.That(outcome.IsProcessed &&
                outcome.ResolutionStatus == MatchDepartureResolutionStatus.TerminatedMatchExit &&
                outcome.ShouldRemoveMatch && _hasRemovedMatch, Is.True);
        }

        [Test]
        public void LeaveMatch_TerminatedFailedAtMaximumAttemptNumber_ReturnsTerminatedMatchExit()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId });
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Failed,
                AttemptNumber = int.MaxValue
            });

            MatchDepartureOutcome outcome = _matchUseCase.LeaveMatch(LobbyCode, FirstUserId);

            Assert.That(outcome.ResolutionStatus, Is.EqualTo(MatchDepartureResolutionStatus.TerminatedMatchExit));
        }

        [Test]
        public void SubmitDepartureResolutionVote_NullRequest_ReturnsInvalidSubmission()
        {
            StartVotingMatch();

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(null, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDepartureResolutionVote_OversizedLobbyCode_ReturnsInvalidSubmission()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers) with
            {
                LobbyCode = OversizedLobbyCode
            };

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDepartureResolutionVote_NoneOption_ReturnsInvalidSubmission()
        {
            StartVotingMatch();
            DepartureResolutionRequest request = CreateVoteRequest(DisconnectionResolutionOption.None);

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.InvalidSubmission));
        }

        [Test]
        public void SubmitDepartureResolutionVote_UnknownLobbyCode_ReturnsMatchUnavailable()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers) with
            {
                LobbyCode = UnknownLobbyCode
            };

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.MatchUnavailable));
        }

        [Test]
        public void SubmitDepartureResolutionVote_OutsiderParticipant_ReturnsParticipantNotAllowed()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers);

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, OutsiderUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitDepartureResolutionVote_DepartedParticipant_ReturnsParticipantNotAllowed()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers);

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FourthUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitDepartureResolutionVote_WrongMatchId_ReturnsParticipantNotAllowed()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers) with
            {
                MatchId = Guid.NewGuid()
            };

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.ParticipantNotAllowed));
        }

        [Test]
        public void SubmitDepartureResolutionVote_WrongMissionAttemptId_ReturnsWrongMissionAttempt()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers) with
            {
                MissionAttemptId = WrongAttemptId
            };

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.WrongMissionAttempt));
        }

        [Test]
        public void SubmitDepartureResolutionVote_VotingNotActive_ReturnsVotingNotActive()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers);

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.VotingNotActive));
        }

        [Test]
        public void SubmitDepartureResolutionVote_DuplicateVoteBySamePlayer_ReturnsAlreadyVoted()
        {
            StartVotingMatch();
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), FirstUserId);
            DepartureResolutionRequest duplicateRequest =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers);

            DepartureResolutionCommit commit =
                _matchUseCase.SubmitDepartureResolutionVote(duplicateRequest, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.AlreadyVoted));
        }

        [Test]
        public void SubmitDepartureResolutionVote_StaleMatchStateVersion_ReturnsStaleMatchState()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers) with
            {
                ExpectedMatchStateVersion = _matchState.MatchStateVersion + VersionOffsetOne
            };

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.Rejection, Is.EqualTo(DepartureResolutionRejection.StaleMatchState));
        }

        [Test]
        public void SubmitDepartureResolutionVote_FirstRestartVote_KeepsVotingResolutionActive()
        {
            StartVotingMatch();
            DepartureResolutionRequest request =
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers);

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.HasStateChanged &&
                commit.ResolutionStatus == MatchDepartureResolutionStatus.VotingResolution, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_ReturnToLobbyVote_ReturnsToLobbyAndRemovesMatch()
        {
            StartVotingMatch();
            DepartureResolutionRequest request = CreateVoteRequest(DisconnectionResolutionOption.ReturnToLobby);

            DepartureResolutionCommit commit = _matchUseCase.SubmitDepartureResolutionVote(request, FirstUserId);

            Assert.That(commit.HasStateChanged &&
                commit.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby &&
                _hasRemovedMatch, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_UnanimousRestartVotes_RestartsMissionWithThreePlayers()
        {
            StartVotingMatch();
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), FirstUserId);
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), SecondUserId);

            DepartureResolutionCommit finalCommit = _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), ThirdUserId);

            Assert.That(finalCommit.HasStateChanged &&
                finalCommit.ResolutionStatus == MatchDepartureResolutionStatus.RestartedWithThreePlayers &&
                !_matchState.DepartureState.IsVotingActive, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_UnanimousRestartVotes_UpdatesParticipantsAndIncrementsAttempt()
        {
            StartVotingMatch();
            int[] expectedParticipants = new[] { FirstUserId, SecondUserId, ThirdUserId };
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), FirstUserId);
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), SecondUserId);

            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), ThirdUserId);

            Assert.That(_matchState.ParticipantUserIds.SequenceEqual(expectedParticipants) &&
                _matchState.MissionAttempt.AttemptNumber == SecondAttemptNumber, Is.True);
        }

        [Test]
        public void SubmitDepartureResolutionVote_UnanimousRestartAtMaxAttemptNumber_CapsAttemptNumberAtMaxValue()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                AttemptNumber = int.MaxValue
            });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), FirstUserId);
            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), SecondUserId);

            _matchUseCase.SubmitDepartureResolutionVote(
                CreateVoteRequest(DisconnectionResolutionOption.RestartMissionWithThreePlayers), ThirdUserId);

            Assert.That(_matchState.MissionAttempt.AttemptNumber, Is.EqualTo(int.MaxValue));
        }

        private void StartControlledMatch(int[] participantUserIds, int targetMissionCount = DefaultTargetMissions)
        {
            _matchState = null;
            _hasRemovedMatch = false;
            _stateStore = Substitute.For<IMatchStateStore>();
            _stateStore.GetOrCreateMatch(LobbyCode, Arg.Any<Func<MatchState>>())
                .Returns(callInfo => _matchState ?? (_matchState = callInfo.ArgAt<Func<MatchState>>(SecondArgIndex)()));
            _stateStore.FindMatch(LobbyCode).Returns(_ => _matchState);
            _stateStore.HasRemovedMatch(LobbyCode).Returns(_ =>
            {
                _hasRemovedMatch = true;
                return true;
            });
            IMissionDeckDealer deckDealer = Substitute.For<IMissionDeckDealer>();
            deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = ThreePlayerTotalTricks,
                HandsBySeat = new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(DiamondFiveCardId) },
                    new[] { DeckRuleSet.GetCardById(DiamondNineCardId), DeckRuleSet.GetCardById(ClubTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubEightCardId), DeckRuleSet.GetCardById(HeartFourCardId) }
                }
            });
            deckDealer.CreateMissionDeal(FourPlayers).Returns(_ => new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = FourPlayerTotalTricks,
                HandsBySeat = new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(DiamondFiveCardId) },
                    new[] { DeckRuleSet.GetCardById(DiamondNineCardId), DeckRuleSet.GetCardById(ClubTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubEightCardId), DeckRuleSet.GetCardById(HeartFourCardId) },
                    new[] { DeckRuleSet.GetCardById(SpadeThreeCardId), DeckRuleSet.GetCardById(SpadeSevenCardId) }
                }
            });
            deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = DiamondOneCardId, IsRevealed = true }
            });
            IMatchClock matchClock = Substitute.For<IMatchClock>();
            matchClock.GetTimestampMilliseconds().Returns(InitialTimestampMilliseconds);
            _matchUseCase = new MatchUseCase(_stateStore, deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = matchClock,
                ParticipantPresence = Substitute.For<IMatchParticipantPresence>(),
                ExperienceRepository = Substitute.For<IExperienceRepository>(),
                Logger = NullLoggerService.Instance
            });
            _matchUseCase.StartMatch(new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = targetMissionCount,
                ParticipantUserIds = participantUserIds
            });
        }

        private void StartVotingMatch()
        {
            StartControlledMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);
        }

        private DepartureResolutionRequest CreateVoteRequest(DisconnectionResolutionOption selectedOption)
        {
            return new DepartureResolutionRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                ExpectedMatchStateVersion = _matchState.MatchStateVersion,
                SelectedOption = selectedOption
            };
        }
    }
}
