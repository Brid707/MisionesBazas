using System.Windows.Input;

using Model.Session;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Shares profile-opening commands and limits guest entry points to the active lobby.</summary>
    public sealed class PlayerProfileCommands
    {
        private const int UnassignedUserId = 0;

        private readonly IPlayerProfileNavigation _profileNavigation;
        private readonly IUserSession _userSession;
        private readonly ILobbySession _lobbySession;
        private readonly bool _canGuestsAccessLobby;

        public PlayerProfileCommands(PlayerProfileCommandDependencies dependencies)
        {
            _profileNavigation = dependencies?.ProfileNavigation;
            _userSession = dependencies?.UserSession;
            _lobbySession = dependencies?.LobbySession;
            _canGuestsAccessLobby = dependencies != null && dependencies.CanGuestsAccessLobby;
            OpenByUserIdCommand = new RelayCommand(OpenByUserId, CanOpenByUserId);
            OpenByUsernameCommand = new RelayCommand(OpenByUsername, CanOpenByUsername);
        }

        public bool CanUseSocialFeatures => HasRegisteredAccount();

        public ICommand OpenByUserIdCommand { get; }

        public ICommand OpenByUsernameCommand { get; }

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
            return _profileNavigation != null && HasRegisteredAccount() && parameter is string username &&
                PlayerProfileLookupRules.IsProfileLookupValid(UnassignedUserId, username.Trim());
        }

        private void OpenByUserId(object parameter)
        {
            if (CanOpenByUserId(parameter))
            {
                _profileNavigation.OpenProfileByUserId((int)parameter);
            }
        }

        private void OpenByUsername(object parameter)
        {
            if (CanOpenByUsername(parameter))
            {
                _profileNavigation.OpenProfileByUsername(((string)parameter).Trim());
            }
        }

        private bool HasRegisteredAccount()
        {
            return _userSession?.CurrentUser?.IdUser > UnassignedUserId &&
                !string.IsNullOrEmpty(_userSession.CurrentUser.AccountSessionToken);
        }
    }
}
