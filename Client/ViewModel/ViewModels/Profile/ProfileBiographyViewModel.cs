using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.Services;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Owns profile load/edit state while retaining drafts after database or network failures.</summary>
    public sealed class ProfileBiographyViewModel : ViewModelBase
    {
        private const string ProfileFeedbackPrefix = "Profile_Error_";
        private const string ProfileNotLoadedKey = "Profile_Status_NotLoaded";
        private const string ProfileGuestReadOnlyKey = "Profile_Message_GuestReadOnly";
        private const string ProfileLoadingKey = "Profile_Status_Loading";
        private const string ProfileSaveSucceededKey = "Profile_Message_SaveSucceeded";
        private const string ProfileDraftPreservedKey = "Profile_Message_DraftPreserved";
        private const string ProfileSaveUnconfirmedKey = "Profile_Error_SaveUnconfirmed";
        private const string ProfileSavingKey = "Profile_Status_Saving";

        private readonly IPlayerProfileClient _profileClient;
        private readonly OwnProfileActivity _activity;
        private readonly IDialogService _dialogService;
        private bool _isBusy;
        private bool _hasLoadedProfile;
        private bool _isBiographyEditing;
        private bool _hasUnconfirmedSave;
        private bool _isSaveInFlight;
        private string _biography = string.Empty;
        private string _biographyDraft = string.Empty;
        private string _feedbackResourceKey;
        private PlayerProfilePresentation _profileDetails;

        public ProfileBiographyViewModel(IPlayerProfileClient profileClient, OwnProfileActivity activity,
            IDialogService dialogService = null)
        {
            _profileClient = profileClient;
            _activity = activity;
            _activity.Invalidated += OnSessionInvalidated;
            _dialogService = dialogService;
            _feedbackResourceKey = IsRegisteredAccount ? ProfileNotLoadedKey : ProfileGuestReadOnlyKey;
            ReloadProfileCommand = new AsyncRelayCommand(LoadOwnProfileAsync, CanReloadProfile);
            EditBiographyCommand = new RelayCommand(BeginBiographyEditing, CanBeginBiographyEditing);
            CancelBiographyCommand = new RelayCommand(CancelBiographyEditing, CanCancelBiographyEditing);
            SaveBiographyCommand = new AsyncRelayCommand(SaveBiographyAsync, CanSaveBiography);
        }

        public ICommand ReloadProfileCommand { get; }

        public ICommand EditBiographyCommand { get; }

        public ICommand CancelBiographyCommand { get; }

        public ICommand SaveBiographyCommand { get; }

        public bool IsRegisteredAccount => _activity.IsRegisteredAccount && _activity.CanUseAccount;

        public int MaximumBiographyLength => PlayerBiographyPolicy.MaximumBiographyLength;

        public PlayerProfilePresentation ProfileDetails
        {
            get => _profileDetails;
            private set => SetProperty(ref _profileDetails, value);
        }

        public string Biography
        {
            get => _biography;
            private set => SetProperty(ref _biography, value);
        }

        public string BiographyDraft
        {
            get => _biographyDraft;
            set
            {
                SetProperty(ref _biographyDraft, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public bool IsBiographyEditing
        {
            get => _isBiographyEditing;
            private set => SetProperty(ref _isBiographyEditing, value);
        }

        public bool HasLoadedProfile
        {
            get => _hasLoadedProfile;
            private set => SetProperty(ref _hasLoadedProfile, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
        }

        public async Task LoadOwnProfileAsync()
        {
            if (CanReloadProfile())
            {
                long version = _activity.Version;
                IsBusy = true;
                FeedbackResourceKey = ProfileLoadingKey;
                try
                {
                    PlayerProfileClientResult result = await _profileClient.GetOwnProfileAsync(
                        _activity.AccountSessionToken);
                    if (_activity.CanApply(version))
                    {
                        ApplyProfileRead(OwnProfileResultPolicy.NormalizeRead(result));
                    }
                }
                finally
                {
                    CompleteOperation(version);
                }
            }
        }

        public void Activate()
        {
            _activity.Activate();
            if (!_activity.CanUseAccount && _activity.IsRegisteredAccount)
            {
                ClearPrivateProfile();
            }
            NotifyAllCommandsCanExecuteChanged();
        }

        public void Deactivate()
        {
            _activity.Deactivate();
            IsBusy = false;
            if (_hasUnconfirmedSave)
            {
                FeedbackResourceKey = ProfileSaveUnconfirmedKey;
            }
        }

        private void ApplyProfileRead(PlayerProfileClientResult profileResult)
        {
            if (profileResult.IsSuccessful && profileResult.Profile != null)
            {
                ProfileDetails = MapProfile(profileResult.Profile);
                Biography = ProfileDetails.Biography ?? string.Empty;
                HasLoadedProfile = true;
                FeedbackResourceKey = string.Empty;
                ResolveUnconfirmedSave();
            }
            else
            {
                FeedbackResourceKey = ProfileFeedbackPrefix + profileResult.FailureReason;
                ReportFailure(profileResult);
            }
        }

        private static PlayerProfilePresentation MapProfile(PlayerProfileDetails profile)
        {
            return new PlayerProfilePresentation
            {
                Username = profile.Username,
                Email = profile.Email,
                AccountCreatedAtUtc = profile.AccountCreatedAtUtc,
                Level = profile.Level,
                TotalXp = profile.TotalXp,
                Biography = profile.Biography
            };
        }

        private void ResolveUnconfirmedSave()
        {
            if (_hasUnconfirmedSave)
            {
                _hasUnconfirmedSave = false;
                if (Biography == BiographyDraft)
                {
                    IsBiographyEditing = false;
                    FeedbackResourceKey = ProfileSaveSucceededKey;
                }
                else
                {
                    FeedbackResourceKey = ProfileDraftPreservedKey;
                }
            }
        }

        private bool CanReloadProfile()
        {
            return IsRegisteredAccount && !IsBusy && !_isSaveInFlight;
        }

        private bool CanBeginBiographyEditing()
        {
            return IsRegisteredAccount && HasLoadedProfile && !IsBusy && !IsBiographyEditing;
        }

        private bool CanCancelBiographyEditing()
        {
            return IsBiographyEditing && !IsBusy && !_hasUnconfirmedSave;
        }

        private bool CanSaveBiography()
        {
            return IsRegisteredAccount && IsBiographyEditing && !IsBusy && !_hasUnconfirmedSave &&
                PlayerBiographyPolicy.IsBiographyValid(BiographyDraft) && BiographyDraft != Biography;
        }

        private void BeginBiographyEditing()
        {
            if (CanBeginBiographyEditing())
            {
                BiographyDraft = Biography;
                IsBiographyEditing = true;
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        private void CancelBiographyEditing()
        {
            if (CanCancelBiographyEditing())
            {
                BiographyDraft = Biography;
                IsBiographyEditing = false;
                FeedbackResourceKey = _hasUnconfirmedSave ? ProfileSaveUnconfirmedKey : string.Empty;
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        private async Task SaveBiographyAsync()
        {
            if (CanSaveBiography())
            {
                long version = _activity.Version;
                IsBusy = true;
                _hasUnconfirmedSave = true;
                _isSaveInFlight = true;
                FeedbackResourceKey = ProfileSavingKey;
                try
                {
                    PlayerProfileClientResult result = await _profileClient.UpdateOwnBiographyAsync(
                        new ProfileBiographyUpdate
                        {
                            AccountSessionToken = _activity.AccountSessionToken,
                            Biography = BiographyDraft
                        });
                    if (_activity.CanApply(version))
                    {
                        ApplyBiographySave(OwnProfileResultPolicy.NormalizeSave(result));
                    }
                }
                finally
                {
                    _isSaveInFlight = false;
                    CompleteOperation(version);
                    NotifyAllCommandsCanExecuteChanged();
                }
            }
        }

        private void ApplyBiographySave(PlayerProfileClientResult saveResult)
        {
            _hasUnconfirmedSave = saveResult.IsSaveUnconfirmed;
            if (saveResult.IsSuccessful)
            {
                Biography = saveResult.SavedBiography;
                IsBiographyEditing = false;
                FeedbackResourceKey = ProfileSaveSucceededKey;
            }
            else
            {
                FeedbackResourceKey = _hasUnconfirmedSave ? ProfileSaveUnconfirmedKey :
                    ProfileFeedbackPrefix + saveResult.FailureReason;
                ReportFailure(saveResult);
            }
        }

        private void CompleteOperation(long version)
        {
            if (_activity.Version == version)
            {
                IsBusy = false;
            }
        }

        private void ReportFailure(PlayerProfileClientResult result)
        {
            if (result.FailureReason == PlayerProfileFailureReason.AccessDenied)
            {
                _activity.RejectAccess();
            }
            else
            {
                ProfileFailureMessageMapper.ShowProfileFailure(_dialogService, result);
            }
        }

        private void OnSessionInvalidated(object sender, EventArgs e)
        {
            ClearPrivateProfile();
        }

        private void ClearPrivateProfile()
        {
            ProfileDetails = null;
            Biography = string.Empty;
            BiographyDraft = string.Empty;
            IsBiographyEditing = false;
            HasLoadedProfile = false;
            _hasUnconfirmedSave = false;
            IsBusy = false;
            FeedbackResourceKey = ProfileFeedbackPrefix + PlayerProfileFailureReason.AccessDenied;
            OnPropertyChanged(nameof(IsRegisteredAccount));
            NotifyAllCommandsCanExecuteChanged();
        }
    }
}
