using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.PlayerProfileService;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Loads public profile data and photos without exposing email or editing controls.</summary>
    public sealed class PlayerProfileViewModel : ViewModelBase, IDisposable
    {
        private const string ProfileAccountDeletedKey = "Profile_Error_AccountDeleted";
        private const string FeedbackKeyPrefix = "Profile_Error_";
        private const string ProfileNotFoundKey = "Profile_Error_ProfileNotFound";
        private const string ProfileNotLoadedKey = "Profile_Status_NotLoaded";
        private const string ProfileGuestHasNoPublicProfileKey = "Profile_Message_GuestHasNoPublicProfile";
        private const string ProfileLoadingKey = "Profile_Status_Loading";
        private const string ProfilePublicReadOnlyKey = "Profile_Message_PublicReadOnly";
        private const string ProfileConnectionFailedKey = "Profile_Error_ConnectionFailed";
        private const string ProfileConnectionTimeoutKey = "Profile_Error_ConnectionTimeout";
        private const string ProfileClientConfigurationInvalidKey = "Profile_Error_ClientConfigurationInvalid";
        private const string ProfileUnavailableReason = "ProfileUnavailable";
        private readonly IPlayerProfileClient _profileClient;
        private readonly IProfileImageCache _profileImageCache;
        private readonly PublicPlayerProfileLookup _profileLookup;
        private AccountAvailabilitySubscription _accountAvailability;
        private IDialogService _dialogService;
        private bool _isAccountDeleted;
        private bool _isBusy;
        private bool _isDisposed;
        private PublicPlayerProfilePresentation _profileDetails;
        private ProfileImageViewModel _profileImage;
        private string _feedbackResourceKey = ProfileNotLoadedKey;

        public PlayerProfileViewModel(IPlayerProfileClient profileClient, IProfileImageCache profileImageCache,
            PublicPlayerProfileLookup profileLookup)
        {
            _profileClient = profileClient;
            _profileImageCache = profileImageCache;
            _profileLookup = profileLookup;
            ReloadProfileCommand = new AsyncRelayCommand(LoadPublicProfileAsync, CanReloadProfile);
            CloseCommand = new RelayCommand(RequestClose);
        }

        public event EventHandler CloseRequested;

        public ICommand ReloadProfileCommand { get; }

        public ICommand CloseCommand { get; }

        public PublicPlayerProfilePresentation ProfileDetails
        {
            get => _profileDetails;
            private set => SetProperty(ref _profileDetails, value);
        }

        public ProfileImageViewModel ProfileImage
        {
            get => _profileImage;
            private set => SetProperty(ref _profileImage, value);
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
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

        /// <summary>Configures the dialog service used to show modal notices on profile errors.</summary>
        /// <param name="dialogService">The dialog service injected from the client composition root.</param>
        public void ConfigureDialogService(IDialogService dialogService)
        {
            _dialogService = dialogService;
        }

        /// <summary>Clears the open profile when its account is deleted and refreshes it periodically.</summary>
        /// <param name="availability">Source that announces deleted accounts.</param>
        /// <param name="logger">Structured logger for recording deferred refreshes.</param>
        public void ObserveAccountAvailability(IAccountAvailability availability, ILoggerService logger)
        {
            _accountAvailability?.Dispose();
            _accountAvailability = new AccountAvailabilitySubscription(availability,
                new AccountAvailabilityHandlerContext
                {
                    InvalidateAccount = OnAccountDeleted,
                    RefreshAsync = LoadPublicProfileAsync
                }, logger);
            int accountUserId = ProfileDetails?.ProfileOwnerUserId ?? _profileLookup?.ProfileOwnerUserId ?? 0;
            if (_accountAvailability.IsAccountDeleted(accountUserId))
            {
                OnAccountDeleted(accountUserId);
            }
        }

        private void OnAccountDeleted(int accountUserId)
        {
            if (accountUserId == (ProfileDetails?.ProfileOwnerUserId ?? _profileLookup?.ProfileOwnerUserId))
            {
                _isAccountDeleted = true;
                ClearProfile();
                FeedbackResourceKey = ProfileAccountDeletedKey;
                NotifyAllCommandsCanExecuteChanged();
                _dialogService?.ShowWarning(MessageCode.ProfileAccountDeleted);
            }
        }

        private bool CanReloadProfile()
        {
            return !IsBusy && !_isDisposed && !_isAccountDeleted && _profileLookup != null &&
                _profileLookup.ProfileOwnerUserId >= 0;
        }

        public async Task LoadPublicProfileAsync()
        {
            if (!_isDisposed && (_profileLookup == null || _profileLookup.ProfileOwnerUserId < 0))
            {
                ClearProfile();
                FeedbackResourceKey = _profileLookup == null
                    ? ProfileNotFoundKey
                    : ProfileGuestHasNoPublicProfileKey;
            }
            else if (CanReloadProfile())
            {
                ClearProfile();
                IsBusy = true;
                FeedbackResourceKey = ProfileLoadingKey;
                try
                {
                    PlayerProfileClientResult profileResult =
                        await _profileClient.GetPublicProfileAsync(_profileLookup);
                    ApplyPublicProfile(profileResult);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        public void ApplyPublicProfile(PlayerProfileClientResult profileResult)
        {
            if (!_isDisposed && !_isAccountDeleted)
            {
                if (profileResult != null && profileResult.IsSuccessful && profileResult.PublicProfile != null &&
                    _accountAvailability?.IsAccountDeleted(profileResult.PublicProfile.ProfileOwnerUserId) != true)
                {
                    ProfileDetails = MapPublicProfile(profileResult.PublicProfile);
                    ProfileImage?.Dispose();
                    ProfileImage = new ProfileImageViewModel(ProfileDetails.ProfileOwnerUserId, _profileImageCache);
                    FeedbackResourceKey = ProfilePublicReadOnlyKey;
                }
                else
                {
                    ClearProfile();
                    FeedbackResourceKey = ResolveFailureFeedback(profileResult);
                    ProfileFailureMessageMapper.ShowProfileFailure(_dialogService, profileResult);
                }
            }
        }

        public static string ResolveFailureFeedback(PlayerProfileClientResult profileResult)
        {
            string transportFeedbackKey = profileResult != null
                ? ResolveTransportFeedbackKey(profileResult.TransportErrorKind)
                : null;
            string failureReasonName = profileResult?.FailureReason?.ToString() ?? ProfileUnavailableReason;
            return transportFeedbackKey ?? FeedbackKeyPrefix + failureReasonName;
        }

        private static string ResolveTransportFeedbackKey(PlayerProfileTransportErrorKind transportErrorKind)
        {
            string feedbackKey;
            switch (transportErrorKind)
            {
                case PlayerProfileTransportErrorKind.ConnectionFailed:
                    feedbackKey = ProfileConnectionFailedKey;
                    break;
                case PlayerProfileTransportErrorKind.ConnectionTimeout:
                    feedbackKey = ProfileConnectionTimeoutKey;
                    break;
                case PlayerProfileTransportErrorKind.ClientConfigurationInvalid:
                    feedbackKey = ProfileClientConfigurationInvalidKey;
                    break;
                default:
                    feedbackKey = null;
                    break;
            }

            return feedbackKey;
        }

        private static PublicPlayerProfilePresentation MapPublicProfile(PublicPlayerProfileDetails profile)
        {
            return new PublicPlayerProfilePresentation
            {
                ProfileOwnerUserId = profile.ProfileOwnerUserId,
                Username = profile.Username,
                AccountCreatedAtUtc = profile.AccountCreatedAtUtc,
                Level = profile.Level,
                TotalXp = profile.TotalXp,
                Biography = profile.Biography
            };
        }

        private void ClearProfile()
        {
            ProfileImage?.Dispose();
            ProfileImage = null;
            ProfileDetails = null;
        }

        private void RequestClose()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            _accountAvailability?.Dispose();
            _isDisposed = true;
            ClearProfile();
        }
    }
}
