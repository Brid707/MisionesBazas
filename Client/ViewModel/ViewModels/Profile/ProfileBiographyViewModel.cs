using System.Threading.Tasks;
using System.Windows.Input;
using Model.PlayerProfileService;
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
        private readonly string _accountSessionToken;
        private readonly IDialogService _dialogService;
        private bool _isBusy;
        private bool _hasLoadedProfile;
        private bool _isBiographyEditing;
        private bool _hasUnconfirmedSave;
        private string _biography = string.Empty;
        private string _biographyDraft = string.Empty;
        private string _feedbackResourceKey;
        private PlayerProfilePresentation _profileDetails;

        public ProfileBiographyViewModel(IPlayerProfileClient profileClient, string accountSessionToken,
            IDialogService dialogService = null)
        {
            _profileClient = profileClient;
            _accountSessionToken = accountSessionToken;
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

        public bool IsRegisteredAccount => !string.IsNullOrWhiteSpace(_accountSessionToken);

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
                IsBusy = true;
                FeedbackResourceKey = ProfileLoadingKey;
                try
                {
                    PlayerProfileClientResult profileResult = await _profileClient.GetOwnProfileAsync(
                        _accountSessionToken);
                    ApplyProfileRead(profileResult);
                }
                finally
                {
                    IsBusy = false;
                }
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
                ProfileFailureMessageMapper.ShowProfileFailure(_dialogService, profileResult);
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
            return IsRegisteredAccount && !IsBusy;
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
                IsBusy = true;
                FeedbackResourceKey = ProfileSavingKey;
                try
                {
                    PlayerProfileClientResult saveResult = await _profileClient.UpdateOwnBiographyAsync(
                        new ProfileBiographyUpdate
                        {
                            AccountSessionToken = _accountSessionToken,
                            Biography = BiographyDraft
                        });
                    ApplyBiographySave(saveResult);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyBiographySave(PlayerProfileClientResult saveResult)
        {
            if (saveResult.IsSuccessful)
            {
                Biography = saveResult.SavedBiography;
                IsBiographyEditing = false;
                FeedbackResourceKey = ProfileSaveSucceededKey;
            }
            else
            {
                _hasUnconfirmedSave = saveResult.IsSaveUnconfirmed;
                FeedbackResourceKey = _hasUnconfirmedSave ? ProfileSaveUnconfirmedKey :
                    ProfileFeedbackPrefix + saveResult.FailureReason;
                ProfileFailureMessageMapper.ShowProfileFailure(_dialogService, saveResult);
            }
        }
    }
}
