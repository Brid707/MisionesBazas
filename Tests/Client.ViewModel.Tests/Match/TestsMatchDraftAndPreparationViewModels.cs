using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchDraftAndPreparationViewModels
    {
        private const string LobbyCode = "DRP15";
        private const string FirstPlayerName = "pilot_one";
        private const string SecondPlayerName = "pilot_two";
        private const string ThirdPlayerName = "pilot_three";
        private const string SelectionFreeCycleKey = "MissionDraft_Label_SelectionFreeCycle";
        private const string ExpectedDraftErrorKey = "MissionDraft_Error_NotDraftTurn";
        private const string SharedMatchUnavailableKey = "Common_Error_MatchUnavailable";
        private const string SelectSingleTrickWinnerKey = "MissionPreparation_Label_SelectSingleTrickWinner";
        private const string SelectFirstAndLastWinnerKey = "MissionPreparation_Label_SelectFirstAndLastWinner";
        private const string ExpectedPreparationErrorKey = "MissionPreparation_Error_CaptainRequired";
        private const string ExpectedHeartProgress = "4/9";
        private const string EligibleParticipantsFieldName = "_eligibleRoleParticipants";

        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int AttemptId = 1;
        private const int MissionThirtyThreeNumber = 33;
        private const int MissionFortyOneNumber = 41;
        private const int MissionFortySixNumber = 46;
        private const int CapturedHeartsCount = 4;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int TwoRolesCount = 2;
        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const long MatchStateVersion = 6L;

        private IMatchClient _matchClient;
        private PlayerMatchSnapshot _snapshot;
        private List<LobbyPlayerItemViewModel> _seatedPlayers;
        private int _synchronizeCount;

        [SetUp]
        public void SetUp()
        {
            _matchClient = Substitute.For<IMatchClient>();
            _synchronizeCount = ZeroCount;
            _seatedPlayers = new List<LobbyPlayerItemViewModel>
            {
                new LobbyPlayerItemViewModel(FirstUserId, FirstPlayerName, true),
                new LobbyPlayerItemViewModel(SecondUserId, SecondPlayerName, false),
                new LobbyPlayerItemViewModel(ThirdUserId, ThirdPlayerName, false)
            };
            _snapshot = new PlayerMatchSnapshot
            {
                MatchId = Guid.NewGuid(),
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = AttemptId,
                    MissionPreparationStageId = Guid.NewGuid(),
                    IsPreparationComplete = false,
                    CurrentObjectiveDraftPlayerUserId = FirstUserId,
                    AvailableObjectiveDraftSubmissionId = Guid.NewGuid()
                }
            };
        }

        [Test]
        public void ApplyObjectiveDraftSnapshot_MixedObjectives_SplitsUnassignedAndSeatedPlayerObjectives()
        {
            Guid unassignedId = Guid.NewGuid();
            Guid assignedId = Guid.NewGuid();
            _snapshot.MissionPreparation.Objectives = new[]
            {
                new MissionObjectiveSnapshot { MissionObjectiveId = unassignedId, CardId = DiamondOneCardId },
                new MissionObjectiveSnapshot
                {
                    MissionObjectiveId = assignedId,
                    CardId = DiamondFiveCardId,
                    AssignedPlayerUserId = SecondUserId
                }
            };
            MatchObjectiveDraftViewModel viewModel = CreateObjectiveDraftViewModel(false);

            viewModel.ApplyObjectiveDraftSnapshot(_snapshot.MissionPreparation);

            Assert.That(viewModel.UnassignedMissionObjectives.Count == SingleCount &&
                _seatedPlayers[SingleCount].MissionObjectives.Count == SingleCount &&
                viewModel.IsObjectiveDraftVisible, Is.True);
        }

        [Test]
        public void SelectMissionObjectiveCommand_LocalDraftTurnWithAvailableObjective_QueuesAndSynchronizes()
        {
            Guid objectiveId = Guid.NewGuid();
            _snapshot.MissionPreparation.Objectives = new[]
            {
                new MissionObjectiveSnapshot { MissionObjectiveId = objectiveId, CardId = DiamondOneCardId }
            };
            MatchObjectiveDraftViewModel viewModel = CreateObjectiveDraftViewModel(false);
            viewModel.ApplyObjectiveDraftSnapshot(_snapshot.MissionPreparation);

            viewModel.SelectMissionObjectiveCommand.Execute(objectiveId);

            Assert.That(viewModel.HasPendingSubmission && _synchronizeCount == SingleCount, Is.True);
        }

        [Test]
        public async Task ConfirmPendingObjectiveDraftAsync_SelectionFreeCycle_ReturnsSelectionFreeCycleKeyAsync()
        {
            Guid draftSubmissionId = _snapshot.MissionPreparation.AvailableObjectiveDraftSubmissionId.Value;
            _matchClient.ProcessObjectiveDraftActionAsync(Arg.Any<MissionObjectiveDraftSubmission>(), FirstUserId)
                .Returns(Task.FromResult(new MissionObjectiveDraftDecision
                {
                    ObjectiveDraftSubmissionId = draftSubmissionId,
                    IsAccepted = true,
                    HasCompletedSelectionFreeCycle = true
                }));
            MatchObjectiveDraftViewModel viewModel = CreateObjectiveDraftViewModel(false);
            viewModel.PassObjectiveDraftCommand.Execute(null);

            string feedback = await viewModel.ConfirmPendingObjectiveDraftAsync();

            Assert.That(feedback == SelectionFreeCycleKey && !viewModel.HasPendingSubmission, Is.True);
        }

        [TestCase(MissionObjectiveDraftRejectionReason.NotDraftTurn, ExpectedDraftErrorKey)]
        [TestCase(MissionObjectiveDraftRejectionReason.MatchUnavailable, SharedMatchUnavailableKey)]
        public async Task ConfirmPendingObjectiveDraftAsync_RejectedDecision_ReturnsErrorKeyAsync(
            MissionObjectiveDraftRejectionReason failureReason, string expectedFeedbackKey)
        {
            Guid draftSubmissionId = _snapshot.MissionPreparation.AvailableObjectiveDraftSubmissionId.Value;
            _matchClient.ProcessObjectiveDraftActionAsync(Arg.Any<MissionObjectiveDraftSubmission>(), FirstUserId)
                .Returns(Task.FromResult(new MissionObjectiveDraftDecision
                {
                    ObjectiveDraftSubmissionId = draftSubmissionId,
                    IsAccepted = false,
                    RejectionReason = failureReason
                }));
            MatchObjectiveDraftViewModel viewModel = CreateObjectiveDraftViewModel(false);
            viewModel.PassObjectiveDraftCommand.Execute(null);

            string feedback = await viewModel.ConfirmPendingObjectiveDraftAsync();

            Assert.That(feedback == expectedFeedbackKey && !viewModel.HasPendingSubmission, Is.True);
        }

        [TestCase(MissionThirtyThreeNumber, SelectSingleTrickWinnerKey)]
        [TestCase(MissionFortyOneNumber, SelectFirstAndLastWinnerKey)]
        public void SpecialPreparationFeedbackKey_RoleSelectionSpecialMissions_ReturnsMissionSpecificKey(
            int missionNumber, string expectedKey)
        {
            _snapshot.MissionPreparation.MissionNumber = missionNumber;
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.RoleSelection;
            MatchSpecialPreparationViewModel specialViewModel = CreatePreparationViewModels().Special;

            string feedbackKey = specialViewModel.SpecialPreparationFeedbackKey;

            Assert.That(specialViewModel.IsSpecialPreparationVisible && feedbackKey == expectedKey, Is.True);
        }

        [Test]
        public void ApplySpecialPreparationSnapshot_PopulatedRolesAndResponses_UpdatesCollections()
        {
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.AssigneeSelection;
            _snapshot.MissionPreparation.EligibleRoleParticipantUserIds = new[] { SecondUserId, ThirdUserId };
            _snapshot.MissionPreparation.BlindObjectiveResponses = new[]
            {
                new BlindObjectiveParticipantSnapshot
                {
                    ParticipantUserId = SecondUserId,
                    Response = BlindObjectiveResponse.Yes
                }
            };
            _snapshot.MissionPreparation.FirstFourTricksWinnerParticipantUserId = SecondUserId;
            _snapshot.MissionPreparation.LastTrickWinnerParticipantUserId = ThirdUserId;
            PreparationViewModelPair preparation = CreatePreparationViewModels();
            MatchSpecialPreparationViewModel specialViewModel = preparation.Special;
            MatchFinalPreparationViewModel finalViewModel = preparation.Final;

            specialViewModel.ApplySpecialPreparationSnapshot(_snapshot.MissionPreparation);

            Assert.That(specialViewModel.EligibleRoleParticipants.Count == TwoRolesCount &&
                specialViewModel.BlindObjectiveResponseDescriptions.Count == SingleCount &&
                finalViewModel.ConfirmedMissionRoles.Count == TwoRolesCount, Is.True);
        }

        [Test]
        public async Task AssignMissionRoleCommand_ValidSelectedParticipant_SubmitsAndConfirmsRoleAsync()
        {
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.RoleSelection;
            _snapshot.MissionPreparation.EligibleRoleParticipantUserIds = new[] { SecondUserId };
            _matchClient.AssignMissionRoleAsync(Arg.Any<MissionRoleAssignmentSubmission>(), FirstUserId)
                .Returns(callInfo => Task.FromResult(new MissionPreparationConfirmation
                {
                    MissionPreparationSubmissionId =
                        callInfo.Arg<MissionRoleAssignmentSubmission>().MissionPreparationSubmissionId
                }));
            MatchSpecialPreparationViewModel specialViewModel = CreatePreparationViewModels().Special;
            specialViewModel.ApplySpecialPreparationSnapshot(_snapshot.MissionPreparation);
            specialViewModel.SelectedRoleParticipant = specialViewModel.EligibleRoleParticipants[ZeroCount];
            specialViewModel.AssignMissionRoleCommand.Execute(null);

            string feedback = await specialViewModel.ConfirmPendingPreparationAsync();

            Assert.That(feedback == null && !specialViewModel.HasPendingPreparation, Is.True);
        }

        [TestCase(MissionPreparationFailureReason.CaptainRequired, ExpectedPreparationErrorKey)]
        [TestCase(MissionPreparationFailureReason.MatchUnavailable, SharedMatchUnavailableKey)]
        public async Task RespondCapableCommand_RejectedByServer_ReturnsErrorKeyAndClearsPendingAsync(
            MissionPreparationFailureReason failureReason, string expectedFeedbackKey)
        {
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.BlindResponses;
            _snapshot.MissionPreparation.CanRespondToBlindObjectives = true;
            _matchClient.RespondToBlindObjectivesAsync(Arg.Any<BlindObjectiveResponseSubmission>(), FirstUserId)
                .Returns(_ => Task.FromException<MissionPreparationConfirmation>(new MatchClientException(
                    new MatchClientFailureDetail
                    {
                        FailureKind = MatchClientFailureKind.MissionPreparationRejected,
                        PreparationFailureReason = failureReason
                    })));
            MatchSpecialPreparationViewModel specialViewModel = CreatePreparationViewModels().Special;
            specialViewModel.RespondCapableCommand.Execute(null);

            string feedback = await specialViewModel.ConfirmPendingPreparationAsync();

            Assert.That(feedback == expectedFeedbackKey && !specialViewModel.HasPendingPreparation, Is.True);
        }

        [Test]
        public void HeartCaptureProgressDisplay_MissionFortySixPreparationComplete_ShowsCapturedRatio()
        {
            _snapshot.MissionPreparation.MissionNumber = MissionFortySixNumber;
            _snapshot.MissionPreparation.IsPreparationComplete = true;
            _snapshot.MissionConditionProgress = new MissionConditionProgressSnapshot
            {
                CapturedHeartCardCount = CapturedHeartsCount
            };
            MatchFinalPreparationViewModel finalViewModel = CreatePreparationViewModels().Final;

            bool isProgressVisible = finalViewModel.IsHeartCaptureProgressVisible;

            Assert.That(isProgressVisible && finalViewModel.HeartCaptureProgressDisplay == ExpectedHeartProgress,
                Is.True);
        }

        [Test]
        public void CanAssignDistribution_SamePlayerSelectedForBothSlots_ReturnsFalse()
        {
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.TrickDistributionSelection;
            _snapshot.MissionPreparation.EligibleRoleParticipantUserIds = new[] { SecondUserId, ThirdUserId };
            PreparationViewModelPair preparation = CreatePreparationViewModels();
            MatchSpecialPreparationViewModel specialViewModel = preparation.Special;
            MatchFinalPreparationViewModel finalViewModel = preparation.Final;
            specialViewModel.ApplySpecialPreparationSnapshot(_snapshot.MissionPreparation);
            finalViewModel.SelectedFirstFourTrickWinner = specialViewModel.EligibleRoleParticipants[ZeroCount];
            finalViewModel.SelectedLastTrickWinner = specialViewModel.EligibleRoleParticipants[ZeroCount];

            bool canAssign = finalViewModel.CanAssignDistribution();

            Assert.That(canAssign, Is.False);
        }

        [Test]
        public async Task AssignTrickDistributionCommand_TwoDistinctEligiblePlayers_ConfirmsViaClientAsync()
        {
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.TrickDistributionSelection;
            _snapshot.MissionPreparation.EligibleRoleParticipantUserIds = new[] { SecondUserId, ThirdUserId };
            _matchClient.AssignMissionTrickDistributionAsync(Arg.Any<MissionTrickDistributionSubmission>(), FirstUserId)
                .Returns(callInfo => Task.FromResult(new MissionPreparationConfirmation
                {
                    MissionPreparationSubmissionId =
                        callInfo.Arg<MissionTrickDistributionSubmission>().MissionPreparationSubmissionId
                }));
            PreparationViewModelPair preparation = CreatePreparationViewModels();
            MatchSpecialPreparationViewModel specialViewModel = preparation.Special;
            MatchFinalPreparationViewModel finalViewModel = preparation.Final;
            specialViewModel.ApplySpecialPreparationSnapshot(_snapshot.MissionPreparation);
            finalViewModel.SelectedFirstFourTrickWinner = specialViewModel.EligibleRoleParticipants[ZeroCount];
            finalViewModel.SelectedLastTrickWinner = specialViewModel.EligibleRoleParticipants[SingleCount];
            finalViewModel.AssignTrickDistributionCommand.Execute(null);

            string feedback = await specialViewModel.ConfirmPendingPreparationAsync();

            Assert.That(feedback == null && !specialViewModel.HasPendingPreparation, Is.True);
        }

        [Test]
        public async Task IdentifyHeartNineOwnerCommand_Allowed_ConfirmsHeartNineIdentificationAsync()
        {
            _snapshot.MissionPreparation.Stage = MissionPreparationStage.HeartNineIdentification;
            _snapshot.MissionPreparation.CanIdentifyHeartNineOwnership = true;
            _matchClient.IdentifyHeartNineOwnerAsync(Arg.Any<HeartNineIdentificationSubmission>(), FirstUserId)
                .Returns(callInfo => Task.FromResult(new MissionPreparationConfirmation
                {
                    MissionPreparationSubmissionId =
                        callInfo.Arg<HeartNineIdentificationSubmission>().MissionPreparationSubmissionId
                }));
            PreparationViewModelPair preparation = CreatePreparationViewModels();
            MatchSpecialPreparationViewModel specialViewModel = preparation.Special;
            MatchFinalPreparationViewModel finalViewModel = preparation.Final;
            finalViewModel.IdentifyHeartNineOwnerCommand.Execute(null);

            string feedback = await specialViewModel.ConfirmPendingPreparationAsync();

            Assert.That(feedback == null && !finalViewModel.HasPendingFinalPreparation, Is.True);
        }

        private Task SynchronizeMatchStubAsync()
        {
            _synchronizeCount++;
            return Task.CompletedTask;
        }

        private MatchBoardSharedContext CreateSharedContext()
        {
            return new MatchBoardSharedContext
            {
                BoardContext = new MatchBoardContext(LobbyCode, FirstUserId, _matchClient),
                SnapshotProvider = () => _snapshot,
                MatchStateVersionProvider = () => MatchStateVersion,
                CanSubmitMatchRequestProvider = () => true,
                ParticipantNameResolver = ResolveName,
                SynchronizeMatchAction = SynchronizeMatchStubAsync,
                SeatedPlayers = _seatedPlayers
            };
        }

        private MatchObjectiveDraftViewModel CreateObjectiveDraftViewModel(bool isSpecialPreparationVisible)
        {
            return new MatchObjectiveDraftViewModel(new MatchObjectiveDraftContext
            {
                Shared = CreateSharedContext(),
                IsSpecialPreparationVisibleProvider = () => isSpecialPreparationVisible,
                IsDisposedProvider = () => false
            });
        }

        private PreparationViewModelPair CreatePreparationViewModels()
        {
            MatchBoardSharedContext shared = CreateSharedContext();
            ObservableCollection<LobbyPlayerItemViewModel> eligibleParticipants =
                new ObservableCollection<LobbyPlayerItemViewModel>();
            MatchFinalPreparationViewModel finalViewModel = new MatchFinalPreparationViewModel(
                new MatchFinalPreparationContext
                {
                    Shared = shared,
                    StageProvider = () => _snapshot.MissionPreparation.Stage,
                    IsMissionPreparationCompleteProvider = () => _snapshot.MissionPreparation.IsPreparationComplete,
                    EligibleRoleParticipants = eligibleParticipants
                });
            MatchSpecialPreparationViewModel specialViewModel = new MatchSpecialPreparationViewModel(
                new MatchSpecialPreparationContext
                {
                    Shared = shared,
                    FinalPreparation = finalViewModel
                });
            FieldInfo eligibleField = typeof(MatchFinalPreparationViewModel).GetField(EligibleParticipantsFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            eligibleField.SetValue(finalViewModel, specialViewModel.EligibleRoleParticipants);
            return new PreparationViewModelPair
            {
                Special = specialViewModel,
                Final = finalViewModel
            };
        }

        private static string ResolveName(int userId)
        {
            string playerName = ThirdPlayerName;
            if (userId == FirstUserId)
            {
                playerName = FirstPlayerName;
            }
            else if (userId == SecondUserId)
            {
                playerName = SecondPlayerName;
            }
            return playerName;
        }

        private sealed class PreparationViewModelPair
        {
            public MatchSpecialPreparationViewModel Special { get; set; }

            public MatchFinalPreparationViewModel Final { get; set; }
        }
    }
}
