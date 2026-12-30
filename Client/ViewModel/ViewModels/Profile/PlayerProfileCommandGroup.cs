using System.Threading.Tasks;
using System.Windows.Input;
using Model.PlayerProfileService;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Shares profile-opening commands and limits guest entry points to the active lobby.</summary>
    public sealed class PlayerProfileCommandGroup : ViewModelBase
    {
        private const int UnassignedUserId = 0;
        private const string ProfileLoadingResourceKey = "Profile_Status_Loading";

        private readonly IDialogService _dialogService;
        private readonly IPlayerProfileClient _profileClient;
        private readonly IPlayerProfileNavigation _profileNavigation;
        private readonly IUserSession _userSession;
        private readonly ILobbySession _lobbySession;
        private readonly IAccountAvailability _accountAvailability;
        private readonly bool _canGuestsAccessLobby;
        private string _feedbackResourceKey = string.Empty;
        private int _usernameRevision;
        private bool _isUsernameLookupInProgress;

        public PlayerProfileCommandGroup(PlayerProfileCommandDependencyContext dependencies)
        {
            _profileNavigation = dependencies?.ProfileNavigation;
            _profileClient = dependencies?.ProfileClient;
            _dialogService = dependencies?.DialogService;
            _userSession = dependencies?.UserSession;
            _lobbySession = dependencies?.LobbySession;
            _accountAvailability = dependencies?.AccountAvailability;
            _canGuestsAccessLobby = dependencies != null && dependencies.CanGuestsAccessLobby;
            OpenByUserIdCommand = new AsyncRelayCommand(OpenByUserIdAsync, CanOpenByUserId);
            OpenByUsernameCommand = new AsyncRelayCommand(OpenByUsernameAsync, CanOpenByUsername);
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
        }

        public bool CanUseSocialFeatures => HasRegisteredAccount();

        public ICommand OpenByUserIdCommand { get; }

        public ICommand OpenByUsernameCommand { get; }

        public void NotifyUsernameChanged()
        {
            _usernameRevision++;
            FeedbackResourceKey = string.Empty;
            NotifyAllCommandsCanExecuteChanged();
        }

        public void ShowUserNotFound()
        {
            FeedbackResourceKey = string.Empty;
            _dialogService?.ShowWarning(MessageCode.FriendUserNotFound);
        }

        private bool CanOpenByUserId(object parameter)
        {
            bool hasActiveGuestLobby = _canGuestsAccessLobby &&
                _lobbySession != null && _lobbySession.HasActiveLobby &&
                !string.IsNullOrEmpty(_userSession?.CurrentUser?.GuestSessionToken);
            return _profileNavigation != null && parameter is int profileOwnerUserId &&
                profileOwnerUserId != UnassignedUserId &&
                (HasRegisteredAccount() || hasActiveGuestLobby);
        }

        private bool CanOpenByUsername(object parameter)
        {
            return !_isUsernameLookupInProgress && _profileClient != null && _profileNavigation != null &&
                HasRegisteredAccount() && parameter is string username &&
                PlayerProfileLookupPolicy.IsProfileLookupValid(UnassignedUserId, username.Trim());
        }

        public async Task OpenByUserIdAsync(object parameter)
        {
            if (CanOpenByUserId(parameter))
            {
                int accountUserId = (int)parameter;
                if (accountUserId < 0)
                {
                    _profileNavigation.OpenProfileByUserId(accountUserId);
                }
                else if (_profileClient != null)
                {
                    await OpenRequestedProfileByIdAsync(accountUserId);
                }
            }
        }

        private async Task OpenRequestedProfileByIdAsync(int accountUserId)
        {
            string accountSessionToken = _userSession.CurrentUser.AccountSessionToken;
            string guestSessionToken = _userSession.CurrentUser.GuestSessionToken;
            FeedbackResourceKey = ProfileLoadingResourceKey;
            PlayerProfileClientResult result = await _profileClient.GetPublicProfileAsync(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = accountUserId,
                AccountSessionToken = accountSessionToken,
                GuestSessionToken = guestSessionToken,
                LobbyCode = _lobbySession?.CurrentLobby?.LobbyCode
            });
            if (_userSession.CurrentUser?.AccountSessionToken == accountSessionToken &&
                _userSession.CurrentUser?.GuestSessionToken == guestSessionToken)
            {
                CompleteUsernameLookup(result);
            }
        }

        public async Task OpenByUsernameAsync(object parameter)
        {
            if (CanOpenByUsername(parameter))
            {
                int requestedRevision = _usernameRevision;
                string accountSessionToken = _userSession.CurrentUser.AccountSessionToken;
                _isUsernameLookupInProgress = true;
                FeedbackResourceKey = ProfileLoadingResourceKey;
                try
                {
                    PlayerProfileClientResult result = await _profileClient.GetPublicProfileAsync(
                        new PublicPlayerProfileLookup
                        {
                            ProfileOwnerUsername = ((string)parameter).Trim(),
                            AccountSessionToken = accountSessionToken
                        });
                    if (requestedRevision == _usernameRevision && HasRegisteredAccount() &&
                        _userSession.CurrentUser.AccountSessionToken == accountSessionToken)
                    {
                        CompleteUsernameLookup(result);
                    }
                }
                finally
                {
                    _isUsernameLookupInProgress = false;
                    NotifyAllCommandsCanExecuteChanged();
                }
            }
        }

        private void CompleteUsernameLookup(PlayerProfileClientResult result)
        {
            if (result != null && result.IsSuccessful && result.PublicProfile != null)
            {
                FeedbackResourceKey = string.Empty;
                if (_accountAvailability?.IsAccountDeleted(result.PublicProfile.ProfileOwnerUserId) == true)
                {
                    ShowUserNotFound();
                }
                else
                {
                    _profileNavigation.OpenLoadedProfile(result.PublicProfile);
                }
            }
            else if (result?.FailureReason == PlayerProfileFailureReason.ProfileNotFound)
            {
                ShowUserNotFound();
            }
            else
            {
                FeedbackResourceKey = PlayerProfileViewModel.ResolveFailureFeedback(result);
                ProfileFailureMessageMapper.ShowProfileFailure(_dialogService, result);
            }
        }

        private bool HasRegisteredAccount()
        {
            return _userSession?.CurrentUser?.IdUser > UnassignedUserId &&
                !string.IsNullOrEmpty(_userSession.CurrentUser.AccountSessionToken);
        }
    }
}
