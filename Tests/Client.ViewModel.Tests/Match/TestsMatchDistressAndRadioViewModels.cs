using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchDistressAndRadioViewModels
    {
        private const string LobbyCode = "DSR15";
        private const string FirstPlayerName = "pilot_one";
        private const string SecondPlayerName = "pilot_two";
        private const string ExpectedWaitingProgress = "1 / 3";
        private const string WaitingUsageKey = "Distress_Status_WaitingUsage";
        private const string DirectionRightKey = "Distress_Button_DirectionRight";
        private const string DistressRejectedNoticeKey = "Distress_Message_RejectedNotice";
        private const string ExpectedDistressErrorKey = "Distress_Error_TrickAlreadyStarted";
        private const string ExpectedRadioErrorKey = "Radio_Error_SilencedByCaptain";
        private const string SharedMatchUnavailableKey = "Common_Error_MatchUnavailable";
        private const string ExpectedRadioUnavailableErrorKey = "Radio_Error_OperationUnavailable";

        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int AttemptId = 1;
        private const int FirstTrickNumber = 1;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int TwoCardsCount = 2;
        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int SpecialRocketFourCardId = 40;
        private const long MatchStateVersion = 4L;

        private IMatchClient _matchClient;
        private PlayerMatchSnapshot _snapshot;
        private List<LobbyPlayerItemViewModel> _seatedPlayers;
        private ObservableCollection<HandCardViewModel> _ownHandCards;
        private int _synchronizeCount;
        private string _lastFeedback;

        [SetUp]
        public void SetUp()
        {
            _matchClient = Substitute.For<IMatchClient>();
            _synchronizeCount = ZeroCount;
            _lastFeedback = null;
            _seatedPlayers = new List<LobbyPlayerItemViewModel>
            {
                new LobbyPlayerItemViewModel(FirstUserId, FirstPlayerName, true),
                new LobbyPlayerItemViewModel(SecondUserId, SecondPlayerName, false),
                new LobbyPlayerItemViewModel(ThirdUserId, SecondPlayerName, false)
            };
            _ownHandCards = new ObservableCollection<HandCardViewModel>
            {
                new HandCardViewModel(DiamondOneCardId, null),
                new HandCardViewModel(DiamondFiveCardId, null),
                new HandCardViewModel(SpecialRocketFourCardId, null)
            };
            _snapshot = new PlayerMatchSnapshot
            {
                MatchId = Guid.NewGuid(),
                CurrentTrickNumber = FirstTrickNumber,
                ParticipantUserIds = new[] { FirstUserId, SecondUserId, ThirdUserId },
                OwnHandCardIds = new[] { DiamondOneCardId, DiamondFiveCardId, SpecialRocketFourCardId },
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = AttemptId,
                    IsPreparationComplete = true
                },
                RadioMode = RadioCommunicationMode.Standard,
                OwnRadioAvailability = new RadioAvailabilitySnapshot { IsAvailable = true }
            };
        }

        [Test]
        public void CanUseDistressSignal_FirstTrickWithNoPlaysOrRadio_ReturnsTrue()
        {
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            bool canUse = viewModel.CanUseDistressSignal && viewModel.OpenDistressSignalDialogCommand.CanExecute(null);

            Assert.That(canUse, Is.True);
        }

        [Test]
        public void CanUseDistressSignal_CardAlreadyPlayedInFirstTrick_ReturnsFalse()
        {
            _snapshot.CurrentTrickCardPlays = new[]
            {
                new MatchCardPlay { PlayerUserId = FirstUserId, CardId = DiamondOneCardId }
            };
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            bool canUse = viewModel.CanUseDistressSignal;

            Assert.That(canUse, Is.False);
        }

        [Test]
        public void ApplyDistressSignalState_VotingToUseAlreadyVoted_ShowsWaitingPanelAndProgress()
        {
            _snapshot.DistressSignal = new DistressSignalSnapshot
            {
                IsInProgress = true,
                CurrentStep = DistressSignalPhase.VotingToUse,
                InitiatorUserId = SecondUserId,
                VotedYesUserIds = new[] { FirstUserId }
            };
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            viewModel.ApplyDistressSignalState(_snapshot);

            Assert.That(viewModel.IsDistressSignalDialogOpen && viewModel.IsDistressWaitingVisible &&
                !viewModel.IsDistressUsageVoteVisible &&
                viewModel.DistressInitiatorName == SecondPlayerName &&
                viewModel.DistressWaitingProgressText == ExpectedWaitingProgress &&
                viewModel.DistressStepWaitingResourceKey == WaitingUsageKey, Is.True);
        }

        [Test]
        public void ApplyDistressSignalState_SelectingCardStep_PopulatesNonSpecialEligibleCards()
        {
            _snapshot.DistressSignal = new DistressSignalSnapshot
            {
                IsInProgress = true,
                CurrentStep = DistressSignalPhase.SelectingCard,
                AgreedDirection = DistressPassDirection.Right
            };
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            viewModel.ApplyDistressSignalState(_snapshot);

            Assert.That(viewModel.EligibleDistressCardIds.Count == TwoCardsCount &&
                !viewModel.EligibleDistressCardIds.Contains(SpecialRocketFourCardId) &&
                viewModel.DistressAgreedDirectionResourceKey == DirectionRightKey, Is.True);
        }

        [Test]
        public void ApplyDistressSignalState_RejectedDistressSignal_SetsRejectionNoticeOnce()
        {
            _snapshot.DistressSignal = new DistressSignalSnapshot { IsInProgress = false, HasBeenRejected = true };
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            viewModel.ApplyDistressSignalState(_snapshot);
            string firstFeedback = _lastFeedback;
            _lastFeedback = null;
            viewModel.ApplyDistressSignalState(_snapshot);

            Assert.That(firstFeedback == DistressRejectedNoticeKey && _lastFeedback == null, Is.True);
        }

        [Test]
        public void ProposeDistressSignalUsageCommand_Accepted_SubmitsProposeUsageAndSynchronizes()
        {
            DistressSignalSubmission sentSubmission = null;
            _matchClient.SubmitDistressSignalAsync(Arg.Any<DistressSignalSubmission>(), FirstUserId).Returns(callInfo =>
            {
                sentSubmission = callInfo.Arg<DistressSignalSubmission>();
                return Task.FromResult(new DistressSignalConfirmation());
            });
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            viewModel.ProposeDistressSignalUsageCommand.Execute(null);

            Assert.That(sentSubmission != null && sentSubmission.ActionType == DistressSignalActionType.ProposeUsage &&
                sentSubmission.IsVoteAccepted && _synchronizeCount == SingleCount, Is.True);
        }

        [Test]
        public void VoteDistressDirectionRightCommand_RejectedByServer_SetsFeedbackAndSynchronizes()
        {
            _snapshot.DistressSignal = new DistressSignalSnapshot
            {
                IsInProgress = true,
                CurrentStep = DistressSignalPhase.VotingDirection
            };
            _matchClient.SubmitDistressSignalAsync(Arg.Any<DistressSignalSubmission>(), FirstUserId)
                .Returns(_ => Task.FromException<DistressSignalConfirmation>(new MatchClientException(
                    new MatchClientFailureDetail
                    {
                        FailureKind = MatchClientFailureKind.DistressSignalRejected,
                        DistressFailureReason = DistressSignalFailureReason.TrickAlreadyStarted
                    })));
            MatchDistressViewModel viewModel = CreateDistressViewModel();

            viewModel.VoteDistressDirectionRightCommand.Execute(null);

            Assert.That(_lastFeedback == ExpectedDistressErrorKey && _synchronizeCount == SingleCount, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task VoteDistressUsageCommand_Accepted_SubmitsSelectedVoteAsync(bool isVoteAccepted)
        {
            SetDistressStep(DistressSignalPhase.VotingToUse);
            MatchDistressViewModel viewModel = CreateDistressViewModel();
            ICommand voteCommand = isVoteAccepted
                ? viewModel.VoteDistressUsageYesCommand
                : viewModel.VoteDistressUsageNoCommand;

            voteCommand.Execute(null);

            await _matchClient.Received(SingleCount).SubmitDistressSignalAsync(
                Arg.Is<DistressSignalSubmission>(submission => submission.IsVoteAccepted == isVoteAccepted &&
                submission.ActionType == DistressSignalActionType.VoteUsage), FirstUserId);
        }

        [TestCase(DistressPassDirection.Left)]
        [TestCase(DistressPassDirection.Right)]
        public async Task VoteDistressDirectionCommand_Accepted_SubmitsSelectedDirectionAsync(
            DistressPassDirection direction)
        {
            SetDistressStep(DistressSignalPhase.VotingDirection);
            MatchDistressViewModel viewModel = CreateDistressViewModel();
            ICommand voteCommand = direction == DistressPassDirection.Left
                ? viewModel.VoteDistressDirectionLeftCommand
                : viewModel.VoteDistressDirectionRightCommand;

            voteCommand.Execute(null);

            await _matchClient.Received(SingleCount).SubmitDistressSignalAsync(
                Arg.Is<DistressSignalSubmission>(submission => submission.SelectedDirection == direction &&
                submission.ActionType == DistressSignalActionType.VoteDirection), FirstUserId);
        }

        [Test]
        public void ConfirmDistressCardSelectionCommand_SelectedCard_SubmitsPassCardWithAgreedDirection()
        {
            _snapshot.DistressSignal = new DistressSignalSnapshot
            {
                IsInProgress = true,
                CurrentStep = DistressSignalPhase.SelectingCard,
                AgreedDirection = DistressPassDirection.Right
            };
            DistressSignalSubmission sentSubmission = null;
            _matchClient.SubmitDistressSignalAsync(Arg.Any<DistressSignalSubmission>(), FirstUserId).Returns(callInfo =>
            {
                sentSubmission = callInfo.Arg<DistressSignalSubmission>();
                return Task.FromResult(new DistressSignalConfirmation());
            });
            MatchDistressViewModel viewModel = CreateDistressViewModel();
            viewModel.SelectDistressCardCommand.Execute(DiamondFiveCardId);

            viewModel.ConfirmDistressCardSelectionCommand.Execute(null);

            Assert.That(sentSubmission != null &&
                sentSubmission.ActionType == DistressSignalActionType.SubmitPassCard &&
                sentSubmission.CardIdToPass == DiamondFiveCardId &&
                sentSubmission.SelectedDirection == DistressPassDirection.Right, Is.True);
        }

        [Test]
        public void ToggleCommunicationModeCommand_WhenCommunicateAllowed_TogglesModeAndHighlights()
        {
            bool hasNotifiedFeedback = false;
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => hasNotifiedFeedback = true);

            viewModel.ToggleCommunicationModeCommand.Execute(null);

            Assert.That(viewModel.IsCommunicationModeActive && hasNotifiedFeedback, Is.True);
        }

        [Test]
        public void SelectedRadioCard_InterferenceMode_PopulatesHiddenMarker()
        {
            _snapshot.RadioMode = RadioCommunicationMode.Interference;
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });

            viewModel.SelectedRadioCard = _ownHandCards[SingleCount];

            Assert.That(viewModel.AvailableRadioMarkers.Count == SingleCount &&
                viewModel.SelectedRadioMarker.Marker == RadioCommunicationMarker.Hidden, Is.True);
        }

        [Test]
        public async Task ExecuteCardCommunicationFromHandAsync_ValidCard_QueuesSubmissionAndSynchronizesAsync()
        {
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });
            viewModel.IsCommunicationModeActive = true;

            await viewModel.ExecuteCardCommunicationFromHandAsync(DiamondFiveCardId);

            Assert.That(viewModel.HasPendingRadio && !viewModel.IsCommunicationModeActive &&
                _synchronizeCount == SingleCount, Is.True);
        }

        [Test]
        public async Task SubmitRadioCommunicationCommand_SelectedMarker_SubmitsSelectedCardAndMarkerAsync()
        {
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });
            viewModel.SelectedRadioCard = _ownHandCards[SingleCount];
            RadioCommunicationMarker expectedMarker = viewModel.SelectedRadioMarker.Marker;
            _matchClient.SubmitRadioCommunicationAsync(Arg.Any<RadioCommunicationSubmission>(), FirstUserId)
                .Returns(callInfo => Task.FromResult(new RadioCommunicationConfirmation
                {
                    RadioCommunicationSubmissionId =
                        callInfo.Arg<RadioCommunicationSubmission>().RadioCommunicationSubmissionId
                }));

            viewModel.SubmitRadioCommunicationCommand.Execute(null);
            await viewModel.ConfirmPendingRadioAsync();

            await _matchClient.Received(SingleCount).SubmitRadioCommunicationAsync(
                Arg.Is<RadioCommunicationSubmission>(submission => submission.CardId == DiamondFiveCardId &&
                submission.SelectedMarker == expectedMarker), FirstUserId);
        }

        [Test]
        public async Task ConfirmPendingRadioAsync_MatchingConfirmation_ClearsPendingWithoutFeedbackAsync()
        {
            _matchClient.SubmitRadioCommunicationAsync(Arg.Any<RadioCommunicationSubmission>(), FirstUserId)
                .Returns(callInfo => Task.FromResult(new RadioCommunicationConfirmation
                {
                    RadioCommunicationSubmissionId =
                        callInfo.Arg<RadioCommunicationSubmission>().RadioCommunicationSubmissionId
                }));
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });
            await viewModel.ExecuteCardCommunicationFromHandAsync(DiamondFiveCardId);

            string feedback = await viewModel.ConfirmPendingRadioAsync();

            Assert.That(feedback == null && !viewModel.HasPendingRadio, Is.True);
        }

        [TestCase(RadioCommunicationFailureReason.SilencedByCaptain, ExpectedRadioErrorKey)]
        [TestCase(RadioCommunicationFailureReason.MatchUnavailable, SharedMatchUnavailableKey)]
        public async Task ConfirmPendingRadioAsync_RejectedByServer_ReturnsErrorKeyAndClearsPendingAsync(
            RadioCommunicationFailureReason failureReason, string expectedFeedbackKey)
        {
            _matchClient.SubmitRadioCommunicationAsync(Arg.Any<RadioCommunicationSubmission>(), FirstUserId)
                .Returns(_ => Task.FromException<RadioCommunicationConfirmation>(new MatchClientException(
                    new MatchClientFailureDetail
                    {
                        FailureKind = MatchClientFailureKind.RadioCommunicationRejected,
                        RadioFailureReason = failureReason
                    })));
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });
            await viewModel.ExecuteCardCommunicationFromHandAsync(DiamondFiveCardId);

            string feedback = await viewModel.ConfirmPendingRadioAsync();

            Assert.That(feedback == expectedFeedbackKey && !viewModel.HasPendingRadio, Is.True);
        }

        [Test]
        public async Task ConfirmPendingRadioAsync_OperationUnavailableRejection_RetainsPendingSubmissionAsync()
        {
            _matchClient.SubmitRadioCommunicationAsync(Arg.Any<RadioCommunicationSubmission>(), FirstUserId)
                .Returns(_ => Task.FromException<RadioCommunicationConfirmation>(new MatchClientException(
                    new MatchClientFailureDetail
                    {
                        FailureKind = MatchClientFailureKind.RadioCommunicationRejected,
                        RadioFailureReason = RadioCommunicationFailureReason.OperationUnavailable
                    })));
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });
            await viewModel.ExecuteCardCommunicationFromHandAsync(DiamondFiveCardId);

            string feedback = await viewModel.ConfirmPendingRadioAsync();

            Assert.That(feedback == ExpectedRadioUnavailableErrorKey && viewModel.HasPendingRadio, Is.True);
        }

        [Test]
        public void ApplyRadioSnapshot_ActiveLocalCommunication_UpdatesHandCardAndCollection()
        {
            _snapshot.RadioCommunications = new[]
            {
                new PlayerRadioCommunicationSnapshot
                {
                    ParticipantUserId = FirstUserId,
                    CommunicatedCardId = DiamondFiveCardId,
                    Marker = RadioCommunicationMarker.Highest,
                    HasCommunicatedCardBeenPlayed = false
                }
            };
            MatchRadioCommunicationViewModel viewModel = CreateRadioViewModel(() => { });

            viewModel.ApplyRadioSnapshot(_snapshot);

            Assert.That(viewModel.RadioCommunications.Count == SingleCount &&
                _ownHandCards[SingleCount].IsCommunicated &&
                _ownHandCards[SingleCount].TokenPosition == RadioTokenPosition.Highest, Is.True);
        }

        private void SetDistressStep(DistressSignalPhase currentStep)
        {
            _snapshot.DistressSignal = new DistressSignalSnapshot
            {
                IsInProgress = true,
                CurrentStep = currentStep
            };
        }

        private MatchBoardSharedContext CreateSharedContext()
        {
            return new MatchBoardSharedContext
            {
                BoardContext = new MatchBoardContext(LobbyCode, FirstUserId, _matchClient),
                SnapshotProvider = () => _snapshot,
                MatchStateVersionProvider = () => MatchStateVersion,
                CanSubmitMatchRequestProvider = () => true,
                ParticipantNameResolver = userId => userId == FirstUserId ? FirstPlayerName : SecondPlayerName,
                SynchronizeMatchAction = () =>
                {
                    _synchronizeCount++;
                    return Task.CompletedTask;
                },
                SeatedPlayers = _seatedPlayers
            };
        }

        private MatchDistressViewModel CreateDistressViewModel()
        {
            return new MatchDistressViewModel(new MatchDistressContext
            {
                Shared = CreateSharedContext(),
                IsDisposedProvider = () => false,
                IsMatchConnectedProvider = () => true,
                IsMissionPreparationCompleteProvider = () => true,
                IsMissionAttemptFinishedProvider = () => false,
                SetFeedbackAction = key => _lastFeedback = key
            });
        }

        private MatchRadioCommunicationViewModel CreateRadioViewModel(Action onFeedbackChanged)
        {
            return new MatchRadioCommunicationViewModel(new MatchRadioCommunicationContext
            {
                Shared = CreateSharedContext(),
                IsMatchInPlayableStateProvider = () => true,
                IsDistressSignalInProgressProvider = () => false,
                IsMissionAttemptFinishedProvider = () => false,
                IsMissionPreparationCompleteProvider = () => true,
                HasLocalPlayerCommunicatedProvider = () => false,
                OwnHandCards = _ownHandCards,
                OnFeedbackChanged = onFeedbackChanged
            });
        }
    }
}
