using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Services;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    public sealed class MatchSpecialPreparationViewModel : ViewModelBase
    {
        private const int MissionThirtyThreeNumber = 33;
        private const int MissionFortyOneNumber = 41;
        private const string MissionPreparationErrorPrefix = "MissionPreparation_Error_";
        private const string MissionPreparationStagePrefix = "MissionPreparation_Stage_";
        private const string SelectSingleTrickWinnerKey = "MissionPreparation_Label_SelectSingleTrickWinner";
        private const string SelectFirstAndLastWinnerKey = "MissionPreparation_Label_SelectFirstAndLastWinner";
        private const string MissionPreparationResponsePrefix = "MissionPreparation_Response_";

        private readonly string _lobbyCode;
        private readonly int _participantUserId;
        private readonly IMatchClient _matchClient;
        private readonly Func<PlayerMatchSnapshot> _snapshotProvider;
        private readonly Func<long> _matchStateVersionProvider;
        private readonly Func<bool> _canSubmitMatchRequestProvider;
        private readonly Func<int, string> _participantNameResolver;
        private readonly Func<Task> _synchronizeMatchAction;
        private readonly List<LobbyPlayerItemViewModel> _seatedPlayers;
        private readonly MatchFinalPreparationViewModel _finalPreparation;

        private MissionRoleAssignmentSubmission _pendingRoleAssignment;
        private BlindObjectiveResponseSubmission _pendingBlindResponse;
        private LobbyPlayerItemViewModel _selectedRoleParticipant;
        private bool _isSpecialPreparationPanelOpen;

        public MatchSpecialPreparationViewModel(MatchSpecialPreparationContext context)
        {
            MatchBoardSharedContext shared = context.Shared;
            _lobbyCode = shared.BoardContext.LobbyCode;
            _participantUserId = shared.BoardContext.ParticipantUserId;
            _matchClient = shared.BoardContext.MatchClient;
            _snapshotProvider = shared.SnapshotProvider;
            _matchStateVersionProvider = shared.MatchStateVersionProvider;
            _canSubmitMatchRequestProvider = shared.CanSubmitMatchRequestProvider;
            _participantNameResolver = shared.ParticipantNameResolver;
            _synchronizeMatchAction = shared.SynchronizeMatchAction;
            _seatedPlayers = shared.SeatedPlayers;
            _finalPreparation = context.FinalPreparation;

            EligibleRoleParticipants = new ObservableCollection<LobbyPlayerItemViewModel>();
            BlindObjectiveResponseDescriptions = new ObservableCollection<BlindObjectiveResponseViewModel>();

            AssignMissionRoleCommand = new AsyncRelayCommand(AssignMissionRoleAsync, CanAssignMissionRole);
            RespondCapableCommand = new AsyncRelayCommand(() => RespondBlindObjectivesAsync(BlindObjectiveResponse.Yes),
                () => CanRespondBlindObjectives);
            RespondNotCapableCommand = new AsyncRelayCommand(
                () => RespondBlindObjectivesAsync(BlindObjectiveResponse.No), () => CanRespondBlindObjectives);
        }

        public ObservableCollection<LobbyPlayerItemViewModel> EligibleRoleParticipants { get; }
        public ObservableCollection<BlindObjectiveResponseViewModel> BlindObjectiveResponseDescriptions { get; }
        public ICommand AssignMissionRoleCommand { get; }
        public ICommand RespondCapableCommand { get; }
        public ICommand RespondNotCapableCommand { get; }

        public bool HasPendingPreparation =>
            _pendingRoleAssignment != null ||
            _pendingBlindResponse != null ||
            _finalPreparation.HasPendingFinalPreparation;

        public MissionPreparationStage PreparationStage =>
            _snapshotProvider()?.MissionPreparation?.Stage ?? MissionPreparationStage.None;

        public bool IsSpecialPreparationPanelOpen
        {
            get => _isSpecialPreparationPanelOpen;
            set => SetProperty(ref _isSpecialPreparationPanelOpen, value && IsSpecialPreparationVisible);
        }

        public LobbyPlayerItemViewModel SelectedRoleParticipant
        {
            get => _selectedRoleParticipant;
            set => SetProperty(ref _selectedRoleParticipant, value);
        }

        public bool IsSpecialPreparationVisible =>
            PreparationStage == MissionPreparationStage.RoleSelection ||
            PreparationStage == MissionPreparationStage.BlindResponses ||
            PreparationStage == MissionPreparationStage.AssigneeSelection ||
            PreparationStage == MissionPreparationStage.HeartNineIdentification ||
            PreparationStage == MissionPreparationStage.TrickDistributionSelection;

        public bool IsRoleAssignmentVisible =>
            EligibleRoleParticipants.Count > 0 && !_finalPreparation.IsTrickDistributionSelection;

        public bool IsBlindResponseChoiceVisible =>
            _snapshotProvider()?.MissionPreparation?.CanRespondToBlindObjectives ?? false;

        public bool AreBlindResponsesVisible =>
            PreparationStage == MissionPreparationStage.BlindResponses ||
            PreparationStage == MissionPreparationStage.AssigneeSelection;

        public bool CanRespondBlindObjectives =>
            _canSubmitMatchRequestProvider() &&
            (_snapshotProvider()?.MissionPreparation?.CanRespondToBlindObjectives ?? false);

        public bool CanSelectRoleParticipant =>
            _canSubmitMatchRequestProvider() && EligibleRoleParticipants.Count > 0;

        public string SpecialPreparationFeedbackKey => GetSpecialPreparationFeedbackKey();

        public bool HasSingleTrickWinner =>
            _snapshotProvider()?.MissionPreparation?.SingleTrickWinnerParticipantUserId.HasValue ?? false;

        public string SingleTrickWinnerParticipantName =>
            _participantNameResolver(_snapshotProvider()?.MissionPreparation?.SingleTrickWinnerParticipantUserId ?? 0);

        private bool CanAssignMissionRole()
        {
            return CanSelectRoleParticipant && SelectedRoleParticipant != null &&
                EligibleRoleParticipants.Contains(SelectedRoleParticipant);
        }

        private async Task AssignMissionRoleAsync()
        {
            if (CanAssignMissionRole())
            {
                PlayerMatchSnapshot snapshot = _snapshotProvider();
                _pendingRoleAssignment = new MissionRoleAssignmentSubmission
                {
                    LobbyCode = _lobbyCode,
                    MatchId = snapshot.MatchId,
                    MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                    MissionPreparationStageId = snapshot.MissionPreparation.MissionPreparationStageId,
                    MissionPreparationSubmissionId = Guid.NewGuid(),
                    ExpectedMatchStateVersion = _matchStateVersionProvider(),
                    SelectedParticipantUserId = SelectedRoleParticipant.IdUser
                };
                await _synchronizeMatchAction();
            }
        }

        private async Task RespondBlindObjectivesAsync(BlindObjectiveResponse response)
        {
            if (CanRespondBlindObjectives)
            {
                PlayerMatchSnapshot snapshot = _snapshotProvider();
                _pendingBlindResponse = new BlindObjectiveResponseSubmission
                {
                    LobbyCode = _lobbyCode,
                    MatchId = snapshot.MatchId,
                    MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                    MissionPreparationStageId = snapshot.MissionPreparation.MissionPreparationStageId,
                    MissionPreparationSubmissionId = Guid.NewGuid(),
                    ExpectedMatchStateVersion = _matchStateVersionProvider(),
                    Response = response
                };
                await _synchronizeMatchAction();
            }
        }

        public async Task<string> ConfirmPendingPreparationAsync()
        {
            string feedback = null;
            if (HasPendingPreparation)
            {
                try
                {
                    Guid expectedIdentity = GetPendingPreparationIdentity();
                    MissionPreparationConfirmation confirmation = await SubmitPendingPreparationAsync();
                    if (confirmation == null || confirmation.MissionPreparationSubmissionId != expectedIdentity)
                    {
                        throw new MatchClientException(new MatchClientFailureDetail
                        {
                            FailureKind = MatchClientFailureKind.AccessDenied,
                            FailureCode = nameof(MissionPreparationFailureReason.OperationUnavailable),
                            AccessFault = new MatchAccessFault
                            {
                                FailureCode = nameof(MissionPreparationFailureReason.OperationUnavailable)
                            }
                        });
                    }
                    ClearPendingPreparation();
                }
                catch (MatchClientException ex) when (ex.Detail.FailureKind ==
                    MatchClientFailureKind.MissionPreparationRejected && ex.Detail.PreparationFailureReason.HasValue)
                {
                    MissionPreparationFailureReason reason = ex.Detail.PreparationFailureReason.Value;
                    feedback = MatchFailureFeedback.CreateResourceKey(MissionPreparationErrorPrefix,
                        reason.ToString());
                    if (reason != MissionPreparationFailureReason.OperationUnavailable)
                    {
                        ClearPendingPreparation();
                    }
                }
            }
            return feedback;
        }

        private Guid GetPendingPreparationIdentity()
        {
            return _pendingRoleAssignment?.MissionPreparationSubmissionId ??
                _pendingBlindResponse?.MissionPreparationSubmissionId ??
                _finalPreparation.GetPendingPreparationIdentity();
        }

        private async Task<MissionPreparationConfirmation> SubmitPendingPreparationAsync()
        {
            MissionPreparationConfirmation confirmation;
            if (_pendingRoleAssignment != null)
            {
                confirmation = await _matchClient.AssignMissionRoleAsync(_pendingRoleAssignment, _participantUserId);
            }
            else if (_pendingBlindResponse != null)
            {
                confirmation = await _matchClient.RespondToBlindObjectivesAsync(_pendingBlindResponse,
                    _participantUserId);
            }
            else
            {
                confirmation = await _finalPreparation.SubmitPendingFinalPreparationAsync();
            }
            return confirmation;
        }

        public void ClearPendingPreparation()
        {
            _pendingRoleAssignment = null;
            _pendingBlindResponse = null;
            _finalPreparation.ClearPendingFinalPreparation();
        }

        private string GetSpecialPreparationFeedbackKey()
        {
            string key = MissionPreparationStagePrefix + PreparationStage;
            if (PreparationStage == MissionPreparationStage.RoleSelection)
            {
                int mission = _snapshotProvider()?.MissionPreparation?.MissionNumber ?? 0;
                if (mission == MissionThirtyThreeNumber)
                {
                    key = SelectSingleTrickWinnerKey;
                }
                if (mission == MissionFortyOneNumber)
                {
                    key = SelectFirstAndLastWinnerKey;
                }
            }
            return key;
        }

        public void ApplySpecialPreparationSnapshot(PlayerMissionPreparationSnapshot preparation)
        {
            int? selectedUserId = SelectedRoleParticipant?.IdUser;
            EligibleRoleParticipants.Clear();
            foreach (int userId in preparation?.EligibleRoleParticipantUserIds ?? Array.Empty<int>())
            {
                LobbyPlayerItemViewModel participant = _seatedPlayers.FirstOrDefault(player => player.IdUser == userId);
                if (participant != null)
                {
                    EligibleRoleParticipants.Add(participant);
                }
            }
            SelectedRoleParticipant = EligibleRoleParticipants.FirstOrDefault(
                player => player.IdUser == selectedUserId);
            BlindObjectiveResponseDescriptions.Clear();
            foreach (BlindObjectiveParticipantSnapshot response in preparation?.BlindObjectiveResponses ??
                Array.Empty<BlindObjectiveParticipantSnapshot>())
            {
                string responseKey = MissionPreparationResponsePrefix + response.Response;
                BlindObjectiveResponseDescriptions.Add(new BlindObjectiveResponseViewModel(
                    _participantNameResolver(response.ParticipantUserId), responseKey));
            }
            if (!IsSpecialPreparationVisible)
            {
                IsSpecialPreparationPanelOpen = false;
            }
            _finalPreparation.ApplyFinalMissionRoles(preparation);
            NotifySpecialPreparationProperties();
        }

        public void NotifySpecialPreparationProperties()
        {
            OnPropertyChanged(nameof(IsSpecialPreparationVisible));
            OnPropertyChanged(nameof(IsRoleAssignmentVisible));
            OnPropertyChanged(nameof(IsBlindResponseChoiceVisible));
            OnPropertyChanged(nameof(AreBlindResponsesVisible));
            OnPropertyChanged(nameof(CanRespondBlindObjectives));
            OnPropertyChanged(nameof(CanSelectRoleParticipant));
            OnPropertyChanged(nameof(SpecialPreparationFeedbackKey));
            OnPropertyChanged(nameof(HasSingleTrickWinner));
            OnPropertyChanged(nameof(SingleTrickWinnerParticipantName));
            _finalPreparation.NotifyFinalPreparationProperties();
        }
    }
}
