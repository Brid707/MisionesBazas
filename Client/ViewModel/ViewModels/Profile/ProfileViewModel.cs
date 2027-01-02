using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for displaying and updating user profile statistics and details.
    /// </summary>
    public sealed class ProfileViewModel : ViewModelBase
    {
        private const string ProfileReturnFailureTemplate = "Profile return failed ({ExceptionType}).";
        private const string LogProfileImageOperationFailed =
            "Profile image update failed with FailureCode={FailureCode} (Feedback={FeedbackCode}).";

        private const string PasswordChangePresentationFailureTemplate =
            "Password change presentation failed. ExceptionType={ExceptionType}.";
        private const string PasswordChangeExitFailureTemplate =
            "Password change sign-in navigation failed. ExceptionType={ExceptionType}.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly ILoggerService _logger;
        private readonly IProfileImagePicker _profileImagePicker;
        private readonly OwnProfileActivity _profileActivity;
        private readonly IProfileImageCache _profileImageCache;
        private readonly IUserSession _userSession;
        private readonly AccountCredentialUiContext _accountCredentials;
        private bool _isPasswordChangeDialogOpen;
        private bool _isProfileImageUploading;
        private ProfileImageFeedback _profileImageFeedbackCode;
        private ProfileImageViewModel _profileImage;

        private string _username;
        private string _email;
        private readonly ILobbySession _lobbySession;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfileViewModel"/> class.
        /// </summary>
        /// <param name="navigationLogging">Grouped navigation, session and logging services.</param>
        /// <param name="profileImagePicker">Selects the local file through a presentation adapter.</param>
        /// <param name="profileInteractions">Provides profile image and account data adapters.</param>
        public ProfileViewModel(ViewModelNavigationLogging navigationLogging, IProfileImagePicker profileImagePicker,
            ProfileInteractionDependencyContext profileInteractions)
        {
            _navigationService = navigationLogging.NavigationService;
            _userSession = navigationLogging.UserSession;
            _logger = navigationLogging.Logger;

            _profileImagePicker = profileImagePicker;
            _profileImageCache = profileInteractions.ProfileImages;
            _dialogService = profileInteractions.DialogService;
            _lobbySession = profileInteractions.LobbySession;
            _profileActivity = new OwnProfileActivity(_userSession);
            BiographyEditor = new ProfileBiographyViewModel(profileInteractions.PlayerProfileClient,
                _profileActivity, _dialogService);
            BiographyEditor.PropertyChanged += OnBiographyEditorPropertyChanged;
            _accountCredentials = profileInteractions.AccountCredentials;
            DeleteOwnAccountCommand = new RelayCommand(DeleteOwnAccount, CanManageOwnAccount);
            ChangeOwnPasswordCommand = new RelayCommand(ChangeOwnPassword, CanChangeOwnPassword);
            ChangeProfilePhotoCommand = new AsyncRelayCommand(ChangeProfilePhotoAsync, CanChangeProfilePhoto);
            LoadCurrentProfile();

            CloseCommand = new RelayCommand(ExecuteClose);
        }

        /// <summary>
        /// Gets or sets the display username of the profile.
        /// </summary>
        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        /// <summary>
        /// Gets or sets the user's registered email address.
        /// </summary>
        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public ICommand CloseCommand { get; }

        public ProfileBiographyViewModel BiographyEditor { get; }

        public ICommand ChangeProfilePhotoCommand { get; }

        public ICommand ChangeOwnPasswordCommand { get; }

        public ICommand DeleteOwnAccountCommand { get; }

        public ProfileImageViewModel ProfileImage
        {
            get => _profileImage;
            private set => SetProperty(ref _profileImage, value);
        }

        public bool IsProfileImageUploading
        {
            get => _isProfileImageUploading;
            private set
            {
                SetProperty(ref _isProfileImageUploading, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public ProfileImageFeedback ProfileImageFeedbackCode
        {
            get => _profileImageFeedbackCode;
            private set => SetProperty(ref _profileImageFeedbackCode, value);
        }

        public void ActivateProfileImage()
        {
            if (ProfileImage == null)
            {
                ProfileImage = new ProfileImageViewModel(_userSession.CurrentUser?.IdUser ?? 0, _profileImageCache);
            }
        }

        public void DeactivateProfileImage()
        {
            ProfileImage?.Dispose();
            ProfileImage = null;
        }

        private void DeleteOwnAccount()
        {
            if (CanManageOwnAccount())
            {
                _navigationService.ShowDialog(ViewId.DeleteAccountDialog);
            }
        }

        private bool CanManageOwnAccount()
        {
            return _profileActivity.CanUseAccount && _accountCredentials != null &&
                BiographyEditor.IsRegisteredAccount &&
                _userSession.CurrentUser?.IdUser > 0 &&
                !string.IsNullOrEmpty(_userSession.CurrentUser.AccountSessionToken);
        }

        private bool CanChangeOwnPassword()
        {
            return !_isPasswordChangeDialogOpen && CanManageOwnAccount() && _accountCredentials.Dialogs != null;
        }

        private void ChangeOwnPassword()
        {
            if (CanChangeOwnPassword())
            {
                _isPasswordChangeDialogOpen = true;
                NotifyAllCommandsCanExecuteChanged();
                try
                {
                    if (IsSignInRequiredAfterPasswordDialog())
                    {
                        ReturnToSignInAfterPasswordChange();
                    }
                }
                finally
                {
                    _isPasswordChangeDialogOpen = false;
                    NotifyAllCommandsCanExecuteChanged();
                }
            }
        }

        private bool IsSignInRequiredAfterPasswordDialog()
        {
            bool isSignInRequired = false;
            try
            {
                isSignInRequired = _accountCredentials.Dialogs.IsSignInRequiredAfterPasswordChange();
            }
            catch (AccountCredentialDialogException ex)
            {
                _logger.Warning(PasswordChangePresentationFailureTemplate,
                    ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                isSignInRequired = ex.IsSignInRequired;
                if (!isSignInRequired)
                {
                    _dialogService.ShowError(MessageCode.PasswordChangeDialogUnavailable);
                }
            }
            return isSignInRequired;
        }

        private void ReturnToSignInAfterPasswordChange()
        {
            _lobbySession.ClearLobby();
            _userSession.ClearSession();
            NotifyAllCommandsCanExecuteChanged();
            try
            {
                if (_navigationService is IAccountExitNavigation accountExitNavigation)
                {
                    accountExitNavigation.ReturnToSignInAndClearHistory();
                }
                else
                {
                    _navigationService.NavigateTo(ViewId.LoginPage);
                }
            }
            catch (AccountCredentialDialogException ex)
            {
                _logger.Warning(PasswordChangeExitFailureTemplate,
                    ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                _dialogService.ShowError(MessageCode.PasswordChangeSignInUnavailable);
            }
        }

        public void Activate()
        {
            BiographyEditor.Activate();
            ActivateProfileImage();
        }

        public void Deactivate()
        {
            BiographyEditor.Deactivate();
            DeactivateProfileImage();
        }

        private bool CanChangeProfilePhoto()
        {
            return _profileActivity.CanUseAccount && !IsProfileImageUploading && _userSession.CurrentUser?.IdUser > 0 &&
                !string.IsNullOrEmpty(_userSession.CurrentUser.AccountSessionToken);
        }

        private async Task ChangeProfilePhotoAsync()
        {
            if (!CanChangeProfilePhoto())
            {
                return;
            }
            long version = _profileActivity.Version;
            IsProfileImageUploading = true;
            ProfileImageFeedbackCode = ProfileImageFeedback.None;
            try
            {
                ProfileImageSelection profileImageSelection = await _profileImagePicker.PickProfileImageAsync();
                if (!_profileActivity.CanApply(version))
                {
                    return;
                }
                await ApplySelectedImageAsync(profileImageSelection, version);
            }
            catch (ProfileImageOperationException ex)
            {
                if (!_profileActivity.CanApply(version))
                {
                    return;
                }
                ProfileImageFeedback feedbackCode = ParseProfileImageFailureCode(ex.FailureCode);
                _logger.Warning(LogProfileImageOperationFailed, ex.FailureCode, feedbackCode);
                ProfileImageFeedbackCode = feedbackCode;
                ProfileFailureMessageMapper.ShowImageError(_dialogService, feedbackCode);
            }
            finally
            {
                IsProfileImageUploading = false;
            }
        }

        private static ProfileImageFeedback ParseProfileImageFailureCode(string failureCode)
        {
            ProfileImageFeedback profileImageFeedback;
            bool isKnownFailureCode = Enum.TryParse(failureCode, out profileImageFeedback);
            return isKnownFailureCode ? profileImageFeedback : ProfileImageFeedback.OperationFailed;
        }

        private void LoadCurrentProfile()
        {
            UserSessionData currentUser = _userSession.CurrentUser;
            if (currentUser != null)
            {
                Username = currentUser.Username;
                Email = currentUser.Email;
            }
            else
            {
                Username = string.Empty;
                Email = string.Empty;
            }

        }

        private void OnBiographyEditorPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ProfileBiographyViewModel.ProfileDetails) &&
                BiographyEditor.ProfileDetails != null)
            {
                Username = BiographyEditor.ProfileDetails.Username;
                Email = BiographyEditor.ProfileDetails.Email;
            }
            else if (!_profileActivity.IsCurrentAccount)
            {
                Username = string.Empty;
                Email = string.Empty;
            }
        }

        private void ExecuteClose()
        {
            try
            {
                if (_navigationService is IOwnProfileNavigation navigation)
                {
                    navigation.GoBackFromProfile();
                }
                else
                {
                    _navigationService.GoBack();
                }
            }
            catch (ProfilePresentationException ex)
            {
                _logger.Warning(ProfileReturnFailureTemplate, ex.InnerException?.GetType().Name ?? ex.GetType().Name);
                _dialogService?.ShowError(MessageCode.ProfileReturnUnavailable);
            }
        }

        private async Task ApplySelectedImageAsync(ProfileImageSelection selection, long version)
        {
            if (selection == null)
            {
                ProfileImageFeedbackCode = ProfileImageFeedback.OperationFailed;
                ProfileFailureMessageMapper.ShowImageError(_dialogService, ProfileImageFeedbackCode);
            }
            else if (selection.SelectedProfileImageBytes != null &&
                selection.SelectionFeedback == ProfileImageFeedback.None)
            {
                ProfileImageFeedbackCode = ProfileImageFeedback.Uploading;
                await _profileImageCache.ChangeOwnProfileImageAsync(selection.SelectedProfileImageBytes);
                if (_profileActivity.CanApply(version))
                {
                    ProfileImageFeedbackCode = ProfileImageFeedback.UploadSucceeded;
                }
            }
            else
            {
                ProfileImageFeedbackCode = selection.SelectionFeedback;
                ProfileFailureMessageMapper.ShowImageError(_dialogService, ProfileImageFeedbackCode);
            }
        }
    }
}
