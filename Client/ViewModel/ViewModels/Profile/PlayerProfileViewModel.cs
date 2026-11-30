using System;
using System.Threading.Tasks;
using System.Windows.Input;

using Model.PlayerProfileService;
using Model.Services;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    /// <summary>Loads public profile data and photos without exposing email or editing controls.</summary>
    public sealed class PlayerProfileViewModel : ViewModelBase, IDisposable
    {
        private const string FeedbackKeyPrefix = "Profile_Error_";
        private const string ProfileNotLoadedKey = "Profile_Status_NotLoaded";
        private const string ProfileGuestHasNoPublicProfileKey = "Profile_Message_GuestHasNoPublicProfile";
        private const string ProfileLoadingKey = "Profile_Status_Loading";
        private const string ProfilePublicReadOnlyKey = "Profile_Message_PublicReadOnly";
        private readonly IPlayerProfileClient _profileClient;
        private readonly IProfileImageCache _profileImageCache;
        private readonly PublicPlayerProfileLookup _profileLookup;
        private bool _isBusy;
        private bool _isDisposed;
        private PublicPlayerProfileDetails _profileDetails;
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

        public PublicPlayerProfileDetails ProfileDetails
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
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private bool CanReloadProfile()
        {
            return !IsBusy && !_isDisposed && _profileLookup != null && _profileLookup.ProfileOwnerUserId >= 0;
        }

        public async Task LoadPublicProfileAsync()
        {
            if (!_isDisposed && (_profileLookup == null || _profileLookup.ProfileOwnerUserId < 0))
            {
                ClearProfile();
                FeedbackResourceKey = _profileLookup == null
                    ? FeedbackKeyPrefix + "ProfileNotFound"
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

        private void ApplyPublicProfile(PlayerProfileClientResult profileResult)
        {
            if (!_isDisposed)
            {
                if (profileResult != null && profileResult.IsSuccessful && profileResult.PublicProfile != null)
                {
                    ProfileDetails = profileResult.PublicProfile;
                    ProfileImage?.Dispose();
                    ProfileImage = new ProfileImageViewModel(ProfileDetails.ProfileOwnerUserId, _profileImageCache);
                    FeedbackResourceKey = ProfilePublicReadOnlyKey;
                }
                else
                {
                    ClearProfile();
                    FeedbackResourceKey = profileResult?.FeedbackResourceKey ??
                        FeedbackKeyPrefix + (profileResult?.FailureReason?.ToString() ?? "ProfileUnavailable");
                }
            }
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
            _isDisposed = true;
            ClearProfile();
        }
    }
}
