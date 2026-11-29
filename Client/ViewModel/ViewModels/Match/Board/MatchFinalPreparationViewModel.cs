using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Services;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    public sealed class MatchFinalPreparationViewModel : ViewModelBase
    {
        private const int MissionFortySixNumber = 46;
        private const string HeartCaptureProgressFormat = "{0}/{1}";
        private const string FirstAndLastRoleLabelKey = "MissionRole_Label_FirstAndLast";
        private const string FirstFourRoleLabelKey = "MissionRole_Label_FirstFour";
        private const string LastTrickRoleLabelKey = "MissionRole_Label_Last";
        private const string HeartNineOwnerRoleLabelKey = "MissionRole_Label_HeartNineOwner";
        private const string HeartCapturerRoleLabelKey = "MissionRole_Label_HeartCapturer";

        private static readonly int RequiredHeartCardCount =
            DeckRules.CreateStandardDeck().Count(card => card.Suit == CardSuit.Heart);

        private readonly string _lobbyCode;
        private readonly int _participantUserId;
        private readonly IMatchClient _matchClient;
        private readonly Func<PlayerMatchSnapshot> _snapshotProvider;
        private readonly Func<long> _matchStateVersionProvider;
        private readonly Func<bool> _canSubmitMatchRequestProvider;
        private readonly Func<MissionPreparationStage> _stageProvider;
        private readonly Func<bool> _isMissionPreparationCompleteProvider;
        private readonly ObservableCollection<LobbyPlayerItemViewModel> _eligibleRoleParticipants;
        private readonly Func<int, string> _participantNameResolver;
        private readonly Func<Task> _synchronizeMatchAction;

        private LobbyPlayerItemViewModel _selectedFirstFourTrickWinner;
        private LobbyPlayerItemViewModel _selectedLastTrickWinner;
        private HeartNineIdentificationSubmission _pendingHeartIdentification;
        private MissionTrickDistributionSubmission _pendingTrickDistribution;

        public MatchFinalPreparationViewModel(MatchFinalPreparationContext context)
        {
            if (context == null || context.Shared == null || context.Shared.BoardContext == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            MatchBoardSharedContext shared = context.Shared;
            _lobbyCode = shared.BoardContext.LobbyCode;
            _participantUserId = shared.BoardContext.ParticipantUserId;
            _matchClient = shared.BoardContext.MatchClient;
            _snapshotProvider = shared.SnapshotProvider;
            _matchStateVersionProvider = shared.MatchStateVersionProvider;
            _canSubmitMatchRequestProvider = shared.CanSubmitMatchRequestProvider;
            _participantNameResolver = shared.ParticipantNameResolver;
            _synchronizeMatchAction = shared.SynchronizeMatchAction;
            _stageProvider = context.StageProvider;
            _isMissionPreparationCompleteProvider = context.IsMissionPreparationCompleteProvider;
            _eligibleRoleParticipants = context.EligibleRoleParticipants;

            ConfirmedMissionRoles = new ObservableCollection<PublicMissionRoleViewModel>();
            IdentifyHeartNineOwnerCommand = new AsyncRelayCommand(
                IdentifyHeartNineOwnerAsync, () => CanIdentifyHeartNineOwnership);
            AssignTrickDistributionCommand = new AsyncRelayCommand(AssignTrickDistributionAsync, CanAssignDistribution);
        }

        public ObservableCollection<PublicMissionRoleViewModel> ConfirmedMissionRoles { get; }
        public ICommand IdentifyHeartNineOwnerCommand { get; }
        public ICommand AssignTrickDistributionCommand { get; }

        public bool HasPendingFinalPreparation =>
            _pendingHeartIdentification != null || _pendingTrickDistribution != null;

        public bool IsTrickDistributionSelection =>
            _stageProvider() == MissionPreparationStage.TrickDistributionSelection;

        public bool IsHeartNineIdentificationStage =>
            _stageProvider() == MissionPreparationStage.HeartNineIdentification;

        public bool IsHeartCaptureProgressVisible =>
            _snapshotProvider()?.MissionPreparation?.MissionNumber == MissionFortySixNumber &&
            _isMissionPreparationCompleteProvider();

        public string HeartCaptureProgressDisplay => string.Format(CultureInfo.InvariantCulture,
            HeartCaptureProgressFormat,
            _snapshotProvider()?.MissionConditionProgress?.CapturedHeartCardCount ?? 0,
            RequiredHeartCardCount);

        public bool CanIdentifyHeartNineOwnership =>
            _canSubmitMatchRequestProvider() &&
            (_snapshotProvider()?.MissionPreparation?.CanIdentifyHeartNineOwnership ?? false);

        public LobbyPlayerItemViewModel SelectedFirstFourTrickWinner
        {
            get => _selectedFirstFourTrickWinner;
            set => SetProperty(ref _selectedFirstFourTrickWinner, value);
        }

        public LobbyPlayerItemViewModel SelectedLastTrickWinner
        {
            get => _selectedLastTrickWinner;
            set => SetProperty(ref _selectedLastTrickWinner, value);
        }

        public bool CanAssignDistribution()
        {
            return _canSubmitMatchRequestProvider() && IsTrickDistributionSelection &&
                SelectedFirstFourTrickWinner != null && SelectedLastTrickWinner != null &&
                SelectedFirstFourTrickWinner != SelectedLastTrickWinner &&
                _eligibleRoleParticipants.Contains(SelectedFirstFourTrickWinner) &&
                _eligibleRoleParticipants.Contains(SelectedLastTrickWinner);
        }

        private async Task IdentifyHeartNineOwnerAsync()
        {
            if (CanIdentifyHeartNineOwnership)
            {
                PlayerMatchSnapshot snapshot = _snapshotProvider();
                _pendingHeartIdentification = new HeartNineIdentificationSubmission
                {
                    LobbyCode = _lobbyCode,
                    MatchId = snapshot.MatchId,
                    MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                    MissionPreparationStageId = snapshot.MissionPreparation.MissionPreparationStageId,
                    MissionPreparationSubmissionId = Guid.NewGuid(),
                    ExpectedMatchStateVersion = _matchStateVersionProvider()
                };
                await _synchronizeMatchAction();
            }
        }

        private async Task AssignTrickDistributionAsync()
        {
            if (CanAssignDistribution())
            {
                PlayerMatchSnapshot snapshot = _snapshotProvider();
                _pendingTrickDistribution = new MissionTrickDistributionSubmission
                {
                    LobbyCode = _lobbyCode,
                    MatchId = snapshot.MatchId,
                    MissionAttemptId = snapshot.MissionPreparation.MissionAttemptId,
                    MissionPreparationStageId = snapshot.MissionPreparation.MissionPreparationStageId,
                    MissionPreparationSubmissionId = Guid.NewGuid(),
                    ExpectedMatchStateVersion = _matchStateVersionProvider(),
                    FirstFourTricksWinnerParticipantUserId = SelectedFirstFourTrickWinner.IdUser,
                    LastTrickWinnerParticipantUserId = SelectedLastTrickWinner.IdUser
                };
                await _synchronizeMatchAction();
            }
        }

        public Guid GetPendingPreparationIdentity()
        {
            return _pendingHeartIdentification?.MissionPreparationSubmissionId ??
                _pendingTrickDistribution.MissionPreparationSubmissionId;
        }

        public async Task<MissionPreparationConfirmation> SubmitPendingFinalPreparationAsync()
        {
            MissionPreparationConfirmation confirmation;
            if (_pendingHeartIdentification != null)
            {
                confirmation = await _matchClient.IdentifyHeartNineOwnerAsync(_pendingHeartIdentification,
                    _participantUserId);
            }
            else
            {
                confirmation = await _matchClient.AssignMissionTrickDistributionAsync(_pendingTrickDistribution,
                    _participantUserId);
            }
            return confirmation;
        }

        public void ClearPendingFinalPreparation()
        {
            _pendingHeartIdentification = null;
            _pendingTrickDistribution = null;
        }

        public void ApplyFinalMissionRoles(PlayerMissionPreparationSnapshot preparation)
        {
            ConfirmedMissionRoles.Clear();
            AddPublicMissionRole(FirstAndLastRoleLabelKey,
                preparation?.FirstAndLastTrickWinnerParticipantUserId);
            AddPublicMissionRole(FirstFourRoleLabelKey, preparation?.FirstFourTricksWinnerParticipantUserId);
            AddPublicMissionRole(LastTrickRoleLabelKey, preparation?.LastTrickWinnerParticipantUserId);
            AddPublicMissionRole(HeartNineOwnerRoleLabelKey, preparation?.HeartNineOwnerParticipantUserId);
            AddPublicMissionRole(HeartCapturerRoleLabelKey, preparation?.RequiredHeartCaptureParticipantUserId);
            NotifyFinalPreparationProperties();
        }

        private void AddPublicMissionRole(string label, int? participantUserId)
        {
            if (participantUserId.HasValue)
            {
                ConfirmedMissionRoles.Add(new PublicMissionRoleViewModel(label,
                    _participantNameResolver(participantUserId.Value)));
            }
        }

        public void NotifyFinalPreparationProperties()
        {
            OnPropertyChanged(nameof(IsTrickDistributionSelection));
            OnPropertyChanged(nameof(IsHeartNineIdentificationStage));
            OnPropertyChanged(nameof(IsHeartCaptureProgressVisible));
            OnPropertyChanged(nameof(HeartCaptureProgressDisplay));
            OnPropertyChanged(nameof(CanIdentifyHeartNineOwnership));
        }
    }
}
