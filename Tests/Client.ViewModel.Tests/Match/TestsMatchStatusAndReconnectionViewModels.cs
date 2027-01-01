using System;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchStatusAndReconnectionViewModels
    {
        private const string LobbyCode = "MCH15";
        private const string FirstPlayerName = "pilot_one";
        private const string SecondPlayerName = "pilot_two";
        private const string DepartedPlayerName = "pilot_four";
        private const string InProgressKey = "MissionEvaluation_Label_InProgress";
        private const string SucceededKey = "MissionEvaluation_Label_Succeeded";
        private const string ExpectedFailedKey = "MissionEvaluation_Error_ObjectiveCapturedByWrongSeat";
        private const string ExpectedXpDisplay = "+150 XP";
        private const string AccessUnavailableKey = "Match_Error_AccessUnavailable";
        private const string DraftLimitKey = "MissionDraft_Error_RequestLimitReached";
        private const string EvaluationUnavailableKey = "MissionEvaluation_Error_Unavailable";
        private const string RetryUnavailableKey = "MissionRetry_Error_PreparationUnavailable";
        private const string RadioUnavailableKey = "Radio_Error_OperationUnavailable";
        private const string PreparationUnavailableKey = "MissionPreparation_Error_OperationUnavailable";

        private const string ExpectedProgressDisplay = "2/10";
        private const string AdvanceCountingDownKey = "MissionTransition_Status_AdvanceCountingDown";
        private const string AwaitingServerKey = "MissionTransition_Status_AwaitingServer";
        private const string ConnectionUnavailableKey = "MissionTransition_Status_ConnectionUnavailable";
        private const string MissionFiveInstructionKey = "MissionInstruction_Label_MissionFive";
        private const string MissionFiftyInstructionKey = "MissionInstruction_Label_MissionFifty";
        private const string ExpectedGraceDisplay = "45 s";
        private const string ExpectedDisconnectedDisplay = "pilot_two, 103";
        private const string ExpectedVotesProgress = "1 / 3";
        private const string ExpectedDepartureErrorKey = "MatchDeparture_Error_AlreadyVoted";

        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourthUserId = 104;
        private const int EarnedXpAmount = 150;
        private const int ZeroValue = 0;
        private const int DefaultAttemptNumber = 1;
        private const int SecondMissionNumber = 2;
        private const int FirstMissionNumber = 1;
        private const int MissionFiveNumber = 5;
        private const int MissionFiftyNumber = 50;
        private const int TenTargetMissions = 10;
        private const int ThreeRemainingParticipants = 3;
        private const int RemainingDelayMilliseconds = 5000;
        private const int RemainingGraceSeconds = 45;
        private const long MatchStateVersion = 7L;

        private bool _hasSynchronized;

        public enum PendingMatchRequest
        {
            None,
            Radio,
            Preparation
        }

        [SetUp]
        public void SetUp()
        {
            _hasSynchronized = false;
        }

        [Test]
        public void ApplyEvaluation_InProgressWithPreparationComplete_EnablesTrickTurnAndInProgressKey()
        {
            MatchEvaluationViewModel viewModel = new MatchEvaluationViewModel();
            MissionEvaluationSnapshot evaluation = new MissionEvaluationSnapshot
            {
                MissionAttemptStatus = MissionAttemptEvaluationStatus.InProgress
            };

            viewModel.ApplyEvaluation(evaluation, true);

            Assert.That(viewModel.IsTrickTurnVisible && !viewModel.IsMissionAttemptFinished &&
                viewModel.MissionEvaluationFeedbackResourceKey == InProgressKey, Is.True);
        }

        [Test]
        public void ApplyEvaluation_SucceededWithXp_DisplaysFormattedXpAndSucceededKey()
        {
            MatchEvaluationViewModel viewModel = new MatchEvaluationViewModel();
            MissionEvaluationSnapshot evaluation = new MissionEvaluationSnapshot
            {
                MissionAttemptStatus = MissionAttemptEvaluationStatus.Succeeded,
                EarnedXp = EarnedXpAmount
            };

            viewModel.ApplyEvaluation(evaluation, true);

            Assert.That(viewModel.IsMissionAttemptSucceeded && viewModel.HasMissionEarnedXp &&
                viewModel.MissionEarnedXpDisplay == ExpectedXpDisplay &&
                viewModel.MissionEvaluationFeedbackResourceKey == SucceededKey, Is.True);
        }

        [Test]
        public void ApplyEvaluation_FailedAttempt_DisplaysFailureKeyAndZeroXp()
        {
            MatchEvaluationViewModel viewModel = new MatchEvaluationViewModel();
            MissionEvaluationSnapshot evaluation = new MissionEvaluationSnapshot
            {
                MissionAttemptStatus = MissionAttemptEvaluationStatus.Failed,
                MissionFailureReason = MissionEvaluationFailureReason.ObjectiveCapturedByWrongSeat,
                EarnedXp = EarnedXpAmount
            };

            viewModel.ApplyEvaluation(evaluation, true);

            Assert.That(viewModel.IsMissionAttemptFailed && !viewModel.HasMissionEarnedXp &&
                viewModel.EarnedXp == ZeroValue &&
                viewModel.MissionEvaluationFeedbackResourceKey == ExpectedFailedKey, Is.True);
        }

        [TestCase(MissionAttemptEvaluationStatus.Succeeded, true, true)]
        [TestCase(MissionAttemptEvaluationStatus.Succeeded, false, false)]
        [TestCase(MissionAttemptEvaluationStatus.Failed, true, false)]
        public void ApplyEvaluation_ExperienceStorageIssue_WarnsOnlyAboutEarnedExperience(
            MissionAttemptEvaluationStatus attemptStatus, bool hasStorageIssue, bool isWarningExpected)
        {
            MatchEvaluationViewModel viewModel = new MatchEvaluationViewModel();
            MissionEvaluationSnapshot evaluation = new MissionEvaluationSnapshot
            {
                MissionAttemptStatus = attemptStatus,
                EarnedXp = EarnedXpAmount,
                HasExperienceStorageIssue = hasStorageIssue
            };

            viewModel.ApplyEvaluation(evaluation, true);

            Assert.That(viewModel.IsExperienceStorageWarningVisible, Is.EqualTo(isWarningExpected));
        }

        [TestCase(MatchAccessFailureReason.RequestLimitReached, PendingMatchRequest.None, DraftLimitKey)]
        [TestCase(MatchAccessFailureReason.MissionEvaluationUnavailable, PendingMatchRequest.None,
            EvaluationUnavailableKey)]
        [TestCase(MatchAccessFailureReason.MissionRetryPreparationUnavailable, PendingMatchRequest.None,
            RetryUnavailableKey)]
        [TestCase(MatchAccessFailureReason.OperationUnavailable, PendingMatchRequest.Radio, RadioUnavailableKey)]
        [TestCase(MatchAccessFailureReason.MissionEvaluationUnavailable, PendingMatchRequest.Preparation,
            PreparationUnavailableKey)]
        [TestCase(null, PendingMatchRequest.None, AccessUnavailableKey)]
        public void GetMatchFaultFeedback_FaultAndPendingContext_ReturnsExpectedResourceKey(
            MatchAccessFailureReason? failureReason, PendingMatchRequest pendingRequest, string expectedKey)
        {
            MatchEvaluationViewModel viewModel = new MatchEvaluationViewModel();
            MatchAccessFault fault = failureReason.HasValue
                ? new MatchAccessFault { FailureReason = failureReason.Value }
                : null;

            string feedbackKey = viewModel.GetMatchFaultFeedback(fault,
                pendingRequest == PendingMatchRequest.Radio, pendingRequest == PendingMatchRequest.Preparation);

            Assert.That(feedbackKey, Is.EqualTo(expectedKey));
        }

        [Test]
        public void ApplyTransitionSnapshot_NullSnapshot_RemainsHiddenWithDefaultAttempt()
        {
            using MatchTransitionViewModel viewModel = new MatchTransitionViewModel(null);

            viewModel.ApplyTransitionSnapshot(null, null, true);

            Assert.That(!viewModel.IsMissionTransitionVisible && viewModel.MissionProgressDisplay == string.Empty &&
                viewModel.CurrentMissionAttemptNumber == DefaultAttemptNumber, Is.True);
        }

        [Test]
        public void ApplyTransitionSnapshot_AdvanceCountingDownWithDelay_ShowsCountdownAndProgress()
        {
            using MatchTransitionViewModel viewModel = new MatchTransitionViewModel(null);
            MissionTransitionSnapshot snapshot = new MissionTransitionSnapshot
            {
                Status = MissionTransitionStatus.CountingDown,
                Kind = MissionTransitionKind.AdvanceToNextMission,
                TargetMissionCount = TenTargetMissions,
                AttemptNumber = DefaultAttemptNumber,
                RemainingDelayMilliseconds = RemainingDelayMilliseconds
            };

            viewModel.ApplyTransitionSnapshot(snapshot, SecondMissionNumber, true);

            Assert.That(viewModel.IsMissionTransitionVisible && viewModel.HasMissionTransitionCountdown &&
                viewModel.MissionProgressDisplay == ExpectedProgressDisplay &&
                viewModel.MissionTransitionStatusResourceKey == AdvanceCountingDownKey, Is.True);
        }

        [Test]
        public void ApplyTransitionSnapshot_CountingDownZeroDelay_ShowsAwaitingServerStatus()
        {
            using MatchTransitionViewModel viewModel = new MatchTransitionViewModel(null);
            MissionTransitionSnapshot snapshot = new MissionTransitionSnapshot
            {
                Status = MissionTransitionStatus.CountingDown,
                RemainingDelayMilliseconds = ZeroValue
            };

            viewModel.ApplyTransitionSnapshot(snapshot, SecondMissionNumber, true);

            Assert.That(viewModel.MissionTransitionStatusResourceKey, Is.EqualTo(AwaitingServerKey));
        }

        [Test]
        public void ApplyTransitionSnapshot_DisconnectedMatch_ShowsConnectionUnavailableStatus()
        {
            using MatchTransitionViewModel viewModel = new MatchTransitionViewModel(null);
            MissionTransitionSnapshot snapshot = new MissionTransitionSnapshot
            {
                Status = MissionTransitionStatus.CountingDown,
                RemainingDelayMilliseconds = RemainingDelayMilliseconds
            };

            viewModel.ApplyTransitionSnapshot(snapshot, SecondMissionNumber, false);

            Assert.That(viewModel.MissionTransitionStatusResourceKey == ConnectionUnavailableKey &&
                !viewModel.HasMissionTransitionCountdown, Is.True);
        }

        [Test]
        public void ApplyTransitionSnapshot_CampaignCompleted_MarksCampaignCompletedTrue()
        {
            using MatchTransitionViewModel viewModel = new MatchTransitionViewModel(null);
            MissionTransitionSnapshot snapshot = new MissionTransitionSnapshot
            {
                Status = MissionTransitionStatus.CampaignCompleted
            };

            viewModel.ApplyTransitionSnapshot(snapshot, MissionFiftyNumber, true);

            Assert.That(viewModel.IsCampaignCompleted && viewModel.IsMissionTransitionVisible, Is.True);
        }

        [Test]
        public void UpdateMissionNumber_MissionWithoutSpecialInstruction_HidesInstruction()
        {
            MatchInstructionsViewModel viewModel = new MatchInstructionsViewModel();

            viewModel.UpdateMissionNumber(FirstMissionNumber);

            Assert.That(!viewModel.IsMissionInstructionVisible &&
                viewModel.MissionInstructionResourceKey == string.Empty, Is.True);
        }

        [TestCase(MissionFiveNumber, MissionFiveInstructionKey)]
        [TestCase(MissionFiftyNumber, MissionFiftyInstructionKey)]
        public void UpdateMissionNumber_MissionWithSpecialInstruction_ShowsExpectedKey(int missionNumber,
            string expectedKey)
        {
            MatchInstructionsViewModel viewModel = new MatchInstructionsViewModel();

            viewModel.UpdateMissionNumber(missionNumber);

            Assert.That(viewModel.IsMissionInstructionVisible &&
                viewModel.MissionInstructionResourceKey == expectedKey, Is.True);
        }

        [Test]
        public void Constructor_NetworkUnavailable_StartsInLocalConnectionLostState()
        {
            INetworkConnectivityMonitor monitor = Substitute.For<INetworkConnectivityMonitor>();
            monitor.IsNetworkAvailable.Returns(false);

            using MatchReconnectionViewModel viewModel = new MatchReconnectionViewModel(new MatchReconnectionContext
            {
                NetworkMonitor = monitor
            });

            Assert.That(viewModel.IsLocalConnectionLost && viewModel.IsReconnectionOverlayVisible &&
                viewModel.RetryReconnectCommand.CanExecute(null), Is.True);
        }

        [Test]
        public void ApplySnapshot_PeerWaitingForReconnection_DisplaysDisconnectedNamesAndGraceSeconds()
        {
            INetworkConnectivityMonitor monitor = Substitute.For<INetworkConnectivityMonitor>();
            monitor.IsNetworkAvailable.Returns(true);
            using MatchReconnectionViewModel viewModel = new MatchReconnectionViewModel(new MatchReconnectionContext
            {
                NetworkMonitor = monitor,
                ParticipantNameResolver = userId => userId == SecondUserId ? SecondPlayerName : string.Empty
            });
            PlayerMatchSnapshot snapshot = new PlayerMatchSnapshot
            {
                Reconnection = new MatchReconnectionSnapshot
                {
                    IsWaitingForReconnection = true,
                    DisconnectedUserIds = new[] { SecondUserId, ThirdUserId },
                    RemainingGraceSeconds = RemainingGraceSeconds
                }
            };

            viewModel.ApplySnapshot(snapshot, false);

            Assert.That(viewModel.IsWaitingForPeerReconnection &&
                viewModel.DisconnectedPlayersDisplay == ExpectedDisconnectedDisplay &&
                viewModel.RemainingGraceSecondsDisplay == ExpectedGraceDisplay, Is.True);
        }

        [Test]
        public void ApplySnapshot_DepartureVoteVisible_SuppressesPeerReconnectionOverlay()
        {
            INetworkConnectivityMonitor monitor = Substitute.For<INetworkConnectivityMonitor>();
            monitor.IsNetworkAvailable.Returns(true);
            using MatchReconnectionViewModel viewModel = new MatchReconnectionViewModel(new MatchReconnectionContext
            {
                NetworkMonitor = monitor
            });
            PlayerMatchSnapshot snapshot = new PlayerMatchSnapshot
            {
                Reconnection = new MatchReconnectionSnapshot
                {
                    IsWaitingForReconnection = true,
                    DisconnectedUserIds = new[] { SecondUserId },
                    RemainingGraceSeconds = RemainingGraceSeconds
                }
            };

            viewModel.ApplySnapshot(snapshot, true);

            Assert.That(!viewModel.IsWaitingForPeerReconnection && !viewModel.IsReconnectionOverlayVisible, Is.True);
        }

        [Test]
        public void RetryReconnectCommand_LocalConnectionLost_InvokesSynchronizeMatchAction()
        {
            INetworkConnectivityMonitor monitor = Substitute.For<INetworkConnectivityMonitor>();
            monitor.IsNetworkAvailable.Returns(true);
            using MatchReconnectionViewModel viewModel = new MatchReconnectionViewModel(new MatchReconnectionContext
            {
                NetworkMonitor = monitor,
                SynchronizeMatchAction = SynchronizeMatchStubAsync
            });
            viewModel.MarkLocalConnectionLost();

            viewModel.RetryReconnectCommand.Execute(null);

            Assert.That(_hasSynchronized, Is.True);
        }

        [Test]
        public void NetworkAvailabilityChanged_TransitionsOfflineThenOnline_MarksLostAndTriggersSync()
        {
            INetworkConnectivityMonitor monitor = Substitute.For<INetworkConnectivityMonitor>();
            monitor.IsNetworkAvailable.Returns(true);
            using MatchReconnectionViewModel viewModel = new MatchReconnectionViewModel(new MatchReconnectionContext
            {
                NetworkMonitor = monitor,
                SynchronizeMatchAction = SynchronizeMatchStubAsync
            });

            monitor.NetworkAvailabilityChanged += Raise.Event<EventHandler<bool>>(monitor, false);
            bool hasBecomeLost = viewModel.IsLocalConnectionLost;
            monitor.NetworkAvailabilityChanged += Raise.Event<EventHandler<bool>>(monitor, true);

            Assert.That(hasBecomeLost && _hasSynchronized, Is.True);
        }

        [Test]
        public void DepartureProperties_ActiveVotingBeforeLocalVote_ShowsProgressAndEnablesVoting()
        {
            PlayerMatchSnapshot snapshot = CreateDepartureVotingSnapshot(new[] { SecondUserId });
            MatchDepartureResolutionViewModel viewModel = CreateDepartureViewModel(snapshot,
                Substitute.For<IMatchClient>(), _ => { });

            bool isReadyToVote = viewModel.IsDepartureVoteVisible &&
                viewModel.DepartedPlayerName == DepartedPlayerName &&
                viewModel.DepartureVotesProgressDisplay == ExpectedVotesProgress &&
                !viewModel.HasLocalPlayerVoted && viewModel.VoteContinueWithThreePlayersCommand.CanExecute(null);

            Assert.That(isReadyToVote, Is.True);
        }

        [Test]
        public void VoteContinueWithThreePlayersCommand_Accepted_SubmitsOptionAndSynchronizes()
        {
            PlayerMatchSnapshot snapshot = CreateDepartureVotingSnapshot(new[] { SecondUserId });
            IMatchClient matchClient = Substitute.For<IMatchClient>();
            MatchDepartureVoteOption? submittedOption = null;
            matchClient.SubmitDepartureResolutionVoteAsync(Arg.Any<DepartureResolutionVoteSubmission>(), FirstUserId)
                .Returns(Task.FromResult(new DepartureResolutionConfirmation()));
            matchClient.When(client => client.SubmitDepartureResolutionVoteAsync(
                Arg.Any<DepartureResolutionVoteSubmission>(), FirstUserId)).Do(callInfo =>
                submittedOption = callInfo.Arg<DepartureResolutionVoteSubmission>().SelectedOption);
            MatchDepartureResolutionViewModel viewModel = CreateDepartureViewModel(snapshot, matchClient,
                _ => { });

            viewModel.VoteContinueWithThreePlayersCommand.Execute(null);

            Assert.That(submittedOption == MatchDepartureVoteOption.RestartMissionWithThreePlayers &&
                _hasSynchronized, Is.True);
        }

        [Test]
        public void VoteReturnToLobbyCommand_RejectedByServer_SetsFeedbackAndSynchronizes()
        {
            PlayerMatchSnapshot snapshot = CreateDepartureVotingSnapshot(new[] { SecondUserId });
            IMatchClient matchClient = Substitute.For<IMatchClient>();
            matchClient.SubmitDepartureResolutionVoteAsync(Arg.Any<DepartureResolutionVoteSubmission>(), FirstUserId)
                .Returns(_ => Task.FromException<DepartureResolutionConfirmation>(new MatchClientException(
                    new MatchClientFailureDetail
                    {
                        FailureKind = MatchClientFailureKind.DepartureResolutionRejected,
                        DepartureFailureReason = DepartureResolutionFailureReason.AlreadyVoted
                    })));
            string feedback = null;
            MatchDepartureResolutionViewModel viewModel = CreateDepartureViewModel(snapshot, matchClient,
                key => feedback = key);

            viewModel.VoteReturnToLobbyCommand.Execute(null);

            Assert.That(feedback == ExpectedDepartureErrorKey && _hasSynchronized, Is.True);
        }

        private Task SynchronizeMatchStubAsync()
        {
            _hasSynchronized = true;
            return Task.CompletedTask;
        }

        private static PlayerMatchSnapshot CreateDepartureVotingSnapshot(int[] votedUserIds)
        {
            return new PlayerMatchSnapshot
            {
                MatchId = Guid.NewGuid(),
                MissionPreparation = new PlayerMissionPreparationSnapshot { MissionAttemptId = DefaultAttemptNumber },
                DepartureResolution = new MatchDepartureResolutionSnapshot
                {
                    IsVotingActive = true,
                    DepartedUserId = FourthUserId,
                    RemainingParticipantsCount = ThreeRemainingParticipants,
                    VotedUserIds = votedUserIds
                }
            };
        }

        private MatchDepartureResolutionViewModel CreateDepartureViewModel(PlayerMatchSnapshot snapshot,
            IMatchClient matchClient, Action<string> setFeedbackAction)
        {
            return new MatchDepartureResolutionViewModel(new MatchDepartureResolutionContext
            {
                LobbyCode = LobbyCode,
                ParticipantUserId = FirstUserId,
                MatchClient = matchClient,
                SnapshotProvider = () => snapshot,
                MatchStateVersionProvider = () => MatchStateVersion,
                CanSubmitMatchRequestProvider = () => true,
                ParticipantNameResolver = userId => userId == FourthUserId ? DepartedPlayerName : FirstPlayerName,
                SynchronizeMatchAction = SynchronizeMatchStubAsync,
                SetFeedbackAction = setFeedbackAction
            });
        }
    }
}
