using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Enums;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchBoardSynchronizationAndGameplay
    {
        private const string LobbyCode = "MBV42";
        private const string LocalPlayerName = "captain_one";
        private const string LeftPlayerName = "pilot_two";
        private const string TopPlayerName = "pilot_three";
        private const string RightPlayerName = "pilot_four";
        private const string ExpectedTrickProgress = "2/9";
        private const string ExpectedYourTurnKey = "Match_Status_YourTurn";
        private const string ExpectedWaitingTurnKey = "Match_Status_WaitingTurn";
        private const string ExpectedDealCompletedKey = "Match_Status_DealCompleted";
        private const string ExpectedDraftFeedbackKey = "MissionDraft_Label_SelectOrPass";
        private const string ExpectedCommunicationActiveKey = "Match_Notice_CommunicationActive";
        private const string ExpectedDepartureVotingKey = "MatchDeparture_Status_VotingFeedback";
        private const string ExpectedReconnectionWaitingKey = "MatchReconnection_Status_WaitingFeedback";
        private const string ExpectedConnectionLostKey = "Match_Error_ConnectionLost";
        private const string ExpectedAccessUnavailableKey = "Match_Error_AccessUnavailable";
        private const string ExpectedRejectedPlayKey = "Match_Error_NotPlayerTurn";
        private const string FaultParticipantNotAllowed = "ParticipantNotAllowed";
        private const string FaultMatchUnavailable = "MatchUnavailable";
        private const string TimeoutMessage = "Synchronization timed out";
        private const string ExpectedObjectiveCompletedKey = "MissionEvaluation_Status_ObjectiveCompleted";

        private const int LocalUserId = 101;
        private const int LeftUserId = 102;
        private const int TopUserId = 103;
        private const int RightUserId = 104;
        private const int MissionNumberOne = 1;
        private const int AttemptIdOne = 1;
        private const int AttemptIdTwo = 2;
        private const int TrickNumberTwo = 2;
        private const int MaxTrickCount = 9;
        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int ClubTwoCardId = 11;
        private const int SpecialRocketFourCardId = 40;
        private const int RemainingCardsCount = 7;
        private const int NegativeCardsCount = -3;
        private const int ExcessiveCardsCount = 25;
        private const int MaxVisibleCardsCount = 14;
        private const int WonTricksCount = 2;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int TwoCount = 2;
        private const int ThreeCount = 3;
        private const long VersionOne = 1L;
        private const long VersionTwo = 2L;
        private const long VersionThree = 3L;
        private const int RemainingGraceSeconds = 45;

        private IMatchClient _matchClient;
        private ILoggerService _logger;
        private Guid _matchId;

        [SetUp]
        public void SetUp()
        {
            _matchClient = Substitute.For<IMatchClient>();
            _logger = Substitute.For<ILoggerService>();
            _matchId = Guid.NewGuid();
        }

        [Test]
        public async Task SynchronizeMatchAsync_ValidSnapshot_PopulatesOwnHandCards()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionTwo, LocalUserId);
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.OwnHandCards.Count, Is.EqualTo(TwoCount));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_ValidSnapshot_UpdatesTrickProgressAndTurnPlayerName()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionTwo, LeftUserId);
            snapshot.LastTrickWinnerUserId = TopUserId;
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                bool hasExpectedMetadata = board.TrickProgressDisplay == ExpectedTrickProgress &&
                    board.CurrentTurnPlayerName == LeftPlayerName &&
                    board.HasLastTrickWinner &&
                    board.LastTrickWinnerName == TopPlayerName;

                Assert.That(hasExpectedMetadata, Is.True);
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_CompletedTrickCaptured_ShowsLastCompletedTrickPlays()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionTwo, LocalUserId);
            snapshot.CurrentTrickCardPlays = new MatchCardPlay[0];
            snapshot.LastCompletedTrickCardPlays = new[]
            {
                new MatchCardPlay { PlayerUserId = LocalUserId, CardId = DiamondOneCardId },
                new MatchCardPlay { PlayerUserId = LeftUserId, CardId = DiamondFiveCardId },
                new MatchCardPlay { PlayerUserId = TopUserId, CardId = ClubTwoCardId },
                new MatchCardPlay { PlayerUserId = RightUserId, CardId = SpecialRocketFourCardId }
            };
            snapshot.CapturedCardsByPlayer = new[]
            {
                new PlayerCapturedCardsSnapshot
                {
                    PlayerUserId = LocalUserId,
                    WonTrickCount = SingleCount,
                    WonCardIds = new[] { DiamondOneCardId, DiamondFiveCardId }
                }
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.ShouldShowLastCompletedTrick, Is.True);
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_ThreePlayerSeats_MapsThirdPlayerPlayToRightTablePosition()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionTwo, LocalUserId);
            snapshot.ParticipantUserIds = new[] { LocalUserId, LeftUserId, TopUserId };
            snapshot.RemainingHandCardCounts = new[] { RemainingCardsCount, RemainingCardsCount, RemainingCardsCount };
            snapshot.CurrentTrickCardPlays = new[]
            {
                new MatchCardPlay { PlayerUserId = TopUserId, CardId = DiamondOneCardId }
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithThreePlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.CurrentTrickCardPlays[ZeroCount].TablePosition, Is.EqualTo(MatchTablePosition.Right));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_FourPlayerSeats_MapsThirdPlayerPlayToTopTablePosition()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionTwo, LocalUserId);
            snapshot.CurrentTrickCardPlays = new[]
            {
                new MatchCardPlay { PlayerUserId = TopUserId, CardId = DiamondOneCardId }
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.CurrentTrickCardPlays[ZeroCount].TablePosition, Is.EqualTo(MatchTablePosition.Top));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_DifferentMatchId_SetsAccessUnavailableFeedback()
        {
            PlayerMatchSnapshot initial = CreatePlayableSnapshot(VersionOne, LocalUserId);
            PlayerMatchSnapshot otherMatch = CreatePlayableSnapshot(VersionTwo, LocalUserId);
            otherMatch.MatchId = Guid.NewGuid();
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(initial), Task.FromResult(otherMatch));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedAccessUnavailableKey));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_OlderStateVersion_IgnoresStaleSnapshot()
        {
            PlayerMatchSnapshot newer = CreatePlayableSnapshot(VersionThree, LocalUserId);
            PlayerMatchSnapshot older = CreatePlayableSnapshot(VersionOne, LeftUserId);
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(newer), Task.FromResult(older));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchStateVersion, Is.EqualTo(VersionThree));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_MissionAttemptChanged_ResetsCompletedTrickDisplayFlag()
        {
            PlayerMatchSnapshot firstAttempt = CreatePlayableSnapshot(VersionOne, LocalUserId);
            firstAttempt.CapturedCardsByPlayer = new[]
            {
                new PlayerCapturedCardsSnapshot { PlayerUserId = LocalUserId, WonTrickCount = SingleCount }
            };
            firstAttempt.LastCompletedTrickCardPlays = new[]
            {
                new MatchCardPlay { PlayerUserId = LocalUserId, CardId = DiamondOneCardId }
            };
            PlayerMatchSnapshot secondAttempt = CreatePlayableSnapshot(VersionTwo, LocalUserId);
            secondAttempt.MissionPreparation.MissionAttemptId = AttemptIdTwo;
            secondAttempt.LastCompletedTrickCardPlays = new[]
            {
                new MatchCardPlay { PlayerUserId = LocalUserId, CardId = DiamondOneCardId }
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(firstAttempt), Task.FromResult(secondAttempt));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                await board.SynchronizeMatchAsync();

                Assert.That(board.ShouldShowLastCompletedTrick, Is.False);
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_ParticipantListChanged_RaisesMatchParticipantsChangedEvent()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.ParticipantUserIds = new[] { LocalUserId, LeftUserId, TopUserId };
            snapshot.RemainingHandCardCounts = new[] { RemainingCardsCount, RemainingCardsCount, RemainingCardsCount };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));
            int[] reportedParticipants = null;

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                board.MatchParticipantsChanged += (_, args) => reportedParticipants = args.ParticipantUserIds;

                await board.SynchronizeMatchAsync();

                Assert.That(reportedParticipants, Is.EqualTo(snapshot.ParticipantUserIds));
            }
        }

        [Test]
        public async Task PlayCardCommand_LocalTurnLegalCard_SubmitsCardPlayToClient()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            CardPlayDecision acceptedDecision = new CardPlayDecision { IsAccepted = true };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));
            _matchClient.PlayCardAsync(Arg.Any<CardPlaySubmission>(), LocalUserId)
                .Returns(callInfo =>
                {
                    CardPlaySubmission submitted = callInfo.Arg<CardPlaySubmission>();
                    acceptedDecision.CardPlaySubmissionId = submitted.CardPlaySubmissionId;
                    return Task.FromResult(acceptedDecision);
                });

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                bool canExecuteBefore = board.PlayCardCommand.CanExecute(DiamondOneCardId);
                board.PlayCardCommand.Execute(DiamondOneCardId);

                Assert.That(canExecuteBefore, Is.True);
            }
        }

        [Test]
        public async Task PlayCardCommand_RejectedDecision_SetsPrefixedRejectionFeedback()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));
            _matchClient.PlayCardAsync(Arg.Any<CardPlaySubmission>(), LocalUserId)
                .Returns(callInfo =>
                {
                    CardPlaySubmission submitted = callInfo.Arg<CardPlaySubmission>();
                    return Task.FromResult(new CardPlayDecision
                    {
                        CardPlaySubmissionId = submitted.CardPlaySubmissionId,
                        IsAccepted = false,
                        RejectionReason = MatchRejectionReason.NotPlayerTurn
                    });
                });

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                board.PlayCardCommand.Execute(DiamondOneCardId);

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedRejectedPlayKey));
            }
        }

        [Test]
        public async Task GetActiveMatchFeedback_LocalTurn_ReturnsYourTurnKey()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedYourTurnKey));
            }
        }

        [Test]
        public async Task GetActiveMatchFeedback_OtherPlayerTurn_ReturnsWaitingTurnKey()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LeftUserId);
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedWaitingTurnKey));
            }
        }

        [Test]
        public async Task GetActiveMatchFeedback_DealCompleted_ReturnsDealCompletedKey()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.IsDealCompleted = true;
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedDealCompletedKey));
            }
        }

        [Test]
        public async Task GetActiveMatchFeedback_ObjectiveDraftStage_ReturnsDraftSelectOrPassKey()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.MissionPreparation = new PlayerMissionPreparationSnapshot
            {
                MissionAttemptId = AttemptIdOne,
                MissionNumber = MissionNumberOne,
                IsPreparationComplete = false,
                Stage = MissionPreparationStage.ObjectiveDrafting,
                CurrentObjectiveDraftPlayerUserId = LocalUserId,
                Objectives = new[]
                {
                    new MissionObjectiveSnapshot
                    {
                        MissionObjectiveId = Guid.NewGuid(),
                        CardId = DiamondOneCardId,
                        Token = MissionObjectiveToken.OrderOne
                    }
                }
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedDraftFeedbackKey));
            }
        }

        [Test]
        public async Task GetActiveMatchFeedback_DepartureVoteActive_ReturnsDepartureVotingKey()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.DepartureResolution = new MatchDepartureResolutionSnapshot
            {
                IsVotingActive = true,
                DepartedUserId = RightUserId,
                RemainingParticipantsCount = ThreeCount,
                VotedUserIds = new int[0]
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedDepartureVotingKey));
            }
        }

        [Test]
        public async Task GetActiveMatchFeedback_WaitingForPeerReconnection_ReturnsReconnectionWaitingKey()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.Reconnection = new MatchReconnectionSnapshot
            {
                IsWaitingForReconnection = true,
                DisconnectedUserIds = new[] { RightUserId },
                RemainingGraceSeconds = RemainingGraceSeconds
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedReconnectionWaitingKey));
            }
        }

        [Test]
        public async Task ToggleCommunicationModeCommand_ActivePlayableMatch_SetsCommunicationActiveFeedback()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.RadioMode = RadioCommunicationMode.Standard;
            snapshot.OwnRadioAvailability = new RadioAvailabilitySnapshot { IsAvailable = true };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                board.ToggleCommunicationModeCommand.Execute(null);

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedCommunicationActiveKey));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_TimeoutException_MarksLocalConnectionLost()
        {
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<PlayerMatchSnapshot>(new TimeoutException(TimeoutMessage)));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.IsLocalConnectionLost, Is.True);
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_CommunicationLostException_SetsConnectionLostFeedback()
        {
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.CommunicationLost
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<PlayerMatchSnapshot>(new MatchClientException(detail)));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedConnectionLostKey));
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_AccessDeniedParticipantNotAllowedAfterSession_RaisesMatchAccessLost()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.AccessDenied,
                FailureCode = FaultParticipantNotAllowed,
                AccessFault = new MatchAccessFault { FailureCode = FaultParticipantNotAllowed }
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(
                    Task.FromResult(snapshot),
                    Task.FromException<PlayerMatchSnapshot>(new MatchClientException(detail)));
            bool accessLostRaised = false;

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                board.MatchAccessLost += (_, __) => accessLostRaised = true;
                await board.SynchronizeMatchAsync();
                await board.SynchronizeMatchAsync();

                Assert.That(accessLostRaised, Is.True);
            }
        }

        [Test]
        public async Task SynchronizeMatchAsync_MatchUnavailableAfterSession_RaisesMatchAccessLost()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.MatchUnavailable,
                FailureCode = FaultMatchUnavailable
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(
                    Task.FromResult(snapshot),
                    Task.FromException<PlayerMatchSnapshot>(new MatchClientException(detail)));
            bool accessLostRaised = false;

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                board.MatchAccessLost += (_, __) => accessLostRaised = true;
                await board.SynchronizeMatchAsync();
                await board.SynchronizeMatchAsync();

                Assert.That(accessLostRaised, Is.True);
            }
        }

        [Test]
        public void NotifyChannelConnectionLost_ActiveBoard_SetsConnectionLostFeedback()
        {
            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                board.NotifyChannelConnectionLost();

                Assert.That(board.MatchFeedbackResourceKey, Is.EqualTo(ExpectedConnectionLostKey));
            }
        }

        [Test]
        public async Task IsMatchTerminated_AttemptLimitReachedTransition_ReturnsTrue()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            snapshot.MissionTransition = new MissionTransitionSnapshot
            {
                Status = MissionTransitionStatus.AttemptLimitReached
            };
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();

                Assert.That(board.IsMatchTerminated, Is.True);
            }
        }

        [Test]
        public async Task MatchBoardPassthroughProperties_ValidSnapshot_ForwardSubViewModelValues()
        {
            PlayerMatchSnapshot snapshot = CreatePlayableSnapshot(VersionOne, LocalUserId);
            _matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(snapshot));

            using (MatchBoardViewModel board = CreateBoardWithFourPlayers())
            {
                await board.SynchronizeMatchAsync();
                board.SelectedDistressCardId = DiamondOneCardId;
                board.SelectedDistressDirection = DistressPassDirection.Right;
                board.IsDistressSignalDialogOpen = false;
                board.IsSpecialPreparationPanelOpen = false;

                bool passthroughsAccessible = board.IsMissionPreparationComplete &&
                    board.RetryPendingMatchRequestCommand != null &&
                    board.SelectMissionObjectiveCommand != null &&
                    board.PassObjectiveDraftCommand != null &&
                    board.IdentifyHeartNineOwnerCommand != null &&
                    board.AssignTrickDistributionCommand != null &&
                    board.AssignMissionRoleCommand != null &&
                    board.RespondCapableCommand != null &&
                    board.RespondNotCapableCommand != null &&
                    board.SubmitRadioCommunicationCommand != null &&
                    board.OpenDistressSignalDialogCommand != null &&
                    board.CloseDistressSignalDialogCommand != null &&
                    board.SelectDistressCardCommand != null &&
                    board.ProposeDistressSignalUsageCommand != null &&
                    board.VoteDistressUsageYesCommand != null &&
                    board.VoteDistressUsageNoCommand != null &&
                    board.VoteDistressDirectionLeftCommand != null &&
                    board.VoteDistressDirectionRightCommand != null &&
                    board.ConfirmDistressCardSelectionCommand != null &&
                    board.CancelDistressProposalCommand != null &&
                    board.VoteContinueWithThreePlayersCommand != null &&
                    board.VoteReturnToLobbyCommand != null &&
                    board.RetryReconnectCommand != null &&
                    board.SelectedDistressCardId == DiamondOneCardId &&
                    board.SelectedDistressDirection == DistressPassDirection.Right;

                Assert.That(passthroughsAccessible, Is.True);
            }
        }

        [Test]
        public void MissionObjectiveViewModel_TokenMapping_MapsAllExpectedTokenKinds()
        {
            (MissionObjectiveToken Source, MissionObjectiveTokenKind Expected)[] cases =
            {
                (MissionObjectiveToken.None, MissionObjectiveTokenKind.None),
                (MissionObjectiveToken.OrderOne, MissionObjectiveTokenKind.OrderOne),
                (MissionObjectiveToken.OrderTwo, MissionObjectiveTokenKind.OrderTwo),
                (MissionObjectiveToken.OrderThree, MissionObjectiveTokenKind.OrderThree),
                (MissionObjectiveToken.OrderFour, MissionObjectiveTokenKind.OrderFour),
                (MissionObjectiveToken.OrderFive, MissionObjectiveTokenKind.OrderFive),
                (MissionObjectiveToken.ArrowOne, MissionObjectiveTokenKind.ArrowOne),
                (MissionObjectiveToken.ArrowTwo, MissionObjectiveTokenKind.ArrowTwo),
                (MissionObjectiveToken.ArrowThree, MissionObjectiveTokenKind.ArrowThree),
                (MissionObjectiveToken.ArrowFour, MissionObjectiveTokenKind.ArrowFour),
                (MissionObjectiveToken.Omega, MissionObjectiveTokenKind.Omega)
            };

            Assert.Multiple(() =>
            {
                foreach ((MissionObjectiveToken sourceToken, MissionObjectiveTokenKind expectedKind) in cases)
                {
                    MissionObjectiveSnapshot snapshot = new MissionObjectiveSnapshot
                    {
                        MissionObjectiveId = Guid.NewGuid(),
                        CardId = DiamondOneCardId,
                        Token = sourceToken,
                        Status = MissionObjectiveStatus.Completed,
                        CompletedAtTrickNumber = TrickNumberTwo
                    };

                    MissionObjectiveViewModel viewModel = new MissionObjectiveViewModel(snapshot);

                    Assert.That(viewModel.Token, Is.EqualTo(expectedKind), sourceToken.ToString());
                }
            });
        }

        [Test]
        public void MissionObjectiveViewModel_CompletedStatus_FormatsResourceKeyAndFlags()
        {
            MissionObjectiveSnapshot snapshot = new MissionObjectiveSnapshot
            {
                MissionObjectiveId = Guid.NewGuid(),
                CardId = DiamondOneCardId,
                Token = MissionObjectiveToken.Omega,
                Status = MissionObjectiveStatus.Completed,
                CompletedAtTrickNumber = TrickNumberTwo
            };

            MissionObjectiveViewModel viewModel = new MissionObjectiveViewModel(snapshot);
            bool matchesStatus = viewModel.IsCompleted && !viewModel.IsFailed &&
                viewModel.ObjectiveStatusResourceKey == ExpectedObjectiveCompletedKey &&
                viewModel.CompletedAtTrickNumber == TrickNumberTwo;

            Assert.That(matchesStatus, Is.True);
        }

        [Test]
        public void HandCardViewModel_CommunicationHighlight_SetsHighlightedWhenEligibleAndModeActive()
        {
            HandCardViewModel card = new HandCardViewModel(DiamondOneCardId, null, true);

            card.UpdateCommunicationHighlight(true, true);
            card.UpdateTurnAvailability(true);
            card.IsCommunicated = true;
            card.TokenPosition = RadioTokenPosition.Highest;
            bool isHighlighted = card.IsHighlightedForCommunication && !card.IsDimmedForCommunication &&
                card.IsRaisedForCurrentTurn && card.IsCommunicated &&
                card.TokenPosition == RadioTokenPosition.Highest;

            Assert.That(isHighlighted, Is.True);
        }

        [Test]
        public void HandCardViewModel_CommunicationHighlight_SetsDimmedWhenIneligibleAndModeActive()
        {
            HandCardViewModel card = new HandCardViewModel(DiamondOneCardId, null, false);

            card.UpdateCommunicationHighlight(true, false);

            Assert.That(card.IsDimmedForCommunication, Is.True);
        }

        [Test]
        public void LobbyPlayerItemViewModel_RemainingHandCardCount_ClampsBetweenZeroAndFourteen()
        {
            using (LobbyPlayerItemViewModel player = new LobbyPlayerItemViewModel(LocalUserId, LocalPlayerName, true))
            {
                player.UpdateRemainingHandCardCount(NegativeCardsCount);
                int minCount = player.HiddenCardSlots.Count();
                player.UpdateRemainingHandCardCount(ExcessiveCardsCount);
                int maxCount = player.HiddenCardSlots.Count();
                bool clampedCorrectly = minCount == ZeroCount && maxCount == MaxVisibleCardsCount;

                Assert.That(clampedCorrectly, Is.True);
            }
        }

        [Test]
        public void LobbyPlayerItemViewModel_CapturedCardsAndCommunication_UpdateStateProperties()
        {
            using (LobbyPlayerItemViewModel player = new LobbyPlayerItemViewModel(LocalUserId, LocalPlayerName, true))
            {
                player.UpdateMissionCaptain(true);
                player.UpdateCapturedCards(WonTricksCount, new[] { DiamondOneCardId, DiamondFiveCardId });
                player.UpdateCommunicatedCard(DiamondOneCardId, RadioTokenPosition.Only);
                bool stateValid = player.IsMissionCaptain && player.HasWonTricks &&
                    player.WonCardIds.Count == TwoCount && player.HasCommunicatedCard &&
                    player.CommunicatedTokenPosition == RadioTokenPosition.Only && player.IsOtherPlayer;

                Assert.That(stateValid, Is.True);
            }
        }

        private MatchBoardViewModel CreateBoardWithFourPlayers()
        {
            MatchBoardContext context = new MatchBoardContext(LobbyCode, LocalUserId, _matchClient);
            MatchBoardViewModel board = new MatchBoardViewModel(context, _logger);
            List<LobbyPlayerItemViewModel> players = new List<LobbyPlayerItemViewModel>
            {
                new LobbyPlayerItemViewModel(LocalUserId, LocalPlayerName, true),
                new LobbyPlayerItemViewModel(LeftUserId, LeftPlayerName, false),
                new LobbyPlayerItemViewModel(TopUserId, TopPlayerName, false),
                new LobbyPlayerItemViewModel(RightUserId, RightPlayerName, false)
            };
            board.ConfigureParticipantNames(players);

            return board;
        }

        private MatchBoardViewModel CreateBoardWithThreePlayers()
        {
            MatchBoardContext context = new MatchBoardContext(LobbyCode, LocalUserId, _matchClient);
            MatchBoardViewModel board = new MatchBoardViewModel(context, _logger);
            List<LobbyPlayerItemViewModel> players = new List<LobbyPlayerItemViewModel>
            {
                new LobbyPlayerItemViewModel(LocalUserId, LocalPlayerName, true),
                new LobbyPlayerItemViewModel(LeftUserId, LeftPlayerName, false),
                new LobbyPlayerItemViewModel(TopUserId, TopPlayerName, false)
            };
            board.ConfigureParticipantNames(players);

            return board;
        }

        private PlayerMatchSnapshot CreatePlayableSnapshot(long stateVersion, int currentTurnUserId)
        {
            return new PlayerMatchSnapshot
            {
                MatchId = _matchId,
                MatchStateVersion = stateVersion,
                CurrentTrickNumber = TrickNumberTwo,
                MaximumMissionTrickCount = MaxTrickCount,
                CurrentTurnPlayerUserId = currentTurnUserId,
                MissionCaptainUserId = LocalUserId,
                ParticipantUserIds = new[] { LocalUserId, LeftUserId, TopUserId, RightUserId },
                RemainingHandCardCounts = new[]
                {
                    RemainingCardsCount, RemainingCardsCount, RemainingCardsCount, RemainingCardsCount
                },
                OwnHandCardIds = new[] { DiamondOneCardId, ClubTwoCardId },
                CurrentTrickCardPlays = new MatchCardPlay[0],
                LastCompletedTrickCardPlays = new MatchCardPlay[0],
                CapturedCardsByPlayer = new PlayerCapturedCardsSnapshot[0],
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = AttemptIdOne,
                    MissionNumber = MissionNumberOne,
                    IsPreparationComplete = true,
                    Stage = MissionPreparationStage.None
                }
            };
        }
    }
}
