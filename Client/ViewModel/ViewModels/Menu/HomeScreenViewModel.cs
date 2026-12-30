using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing interactions on the initial home screen.
    /// Exposes commands for navigating to authentication views, guest access, and language selection.
    /// </summary>
    public sealed class HomeScreenViewModel : ViewModelBase
    {
        private const int UnassignedUserId = 0;
        private const string LogOpenLanguageSelectorError = "Error opening language selector dialog.";

        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly IUserSession _userSession;
        private readonly ILoggerService _logger;
        private readonly IGuestSessionClient _guestSessionClient;
        private bool _isGuestSessionPending;

        /// <summary>
        /// Initializes a new instance of the <see cref="HomeScreenViewModel"/> class.
        /// </summary>
        /// <param name="uiServices">Navigation, dialog, session and logging collaborators.</param>
        /// <param name="guestSessionClient">Client that requests guest identities from the server.</param>
        public HomeScreenViewModel(ViewModelUiContext uiServices, IGuestSessionClient guestSessionClient)
        {
            _navigationService = uiServices.NavigationService;
            _dialogService = uiServices.DialogService;
            _userSession = uiServices.UserSession;
            _logger = uiServices.Logger;
            _guestSessionClient = guestSessionClient;

            SignUpCommand = new RelayCommand(ExecuteSignUp, CanExecuteHomeAction);
            LoginCommand = new RelayCommand(ExecuteLogin, CanExecuteHomeAction);
            GuestCommand = new AsyncRelayCommand(ExecuteGuestAsync, CanExecuteHomeAction);
            SelectLanguageCommand = new RelayCommand(ExecuteSelectLanguage, CanExecuteHomeAction);
        }

        public ICommand SignUpCommand { get; }

        public ICommand LoginCommand { get; }

        public ICommand GuestCommand { get; }

        public ICommand SelectLanguageCommand { get; }

        private bool CanExecuteHomeAction()
        {
            return !_isGuestSessionPending;
        }

        private void ExecuteSignUp()
        {
            _navigationService.NavigateTo(ViewId.RegisterPage);
        }

        private void ExecuteLogin()
        {
            _navigationService.NavigateTo(ViewId.LoginPage);
        }

        private async Task ExecuteGuestAsync()
        {
            UpdateGuestSessionPending(true);
            try
            {
                User guest = await _guestSessionClient.StartGuestSessionAsync();
                CompleteGuestEntry(guest);
            }
            finally
            {
                UpdateGuestSessionPending(false);
            }
        }

        private void UpdateGuestSessionPending(bool isPending)
        {
            _isGuestSessionPending = isPending;
            NotifyAllCommandsCanExecuteChanged();
        }

        private void CompleteGuestEntry(User guest)
        {
            if (IsGuestIdentityValid(guest))
            {
                _userSession.SetUser(new UserSessionData
                {
                    IdUser = guest.IdUser,
                    Username = ResolveGuestUsername(guest),
                    Email = string.Empty,
                    GuestSessionToken = guest.AccountSessionToken
                });
                _navigationService.NavigateTo(ViewId.GameMenu);
            }
            else
            {
                _dialogService.ShowError(MessageCode.ConnectionFailed);
            }
        }

        private static string ResolveGuestUsername(User guest)
        {
            string username = string.Empty;

            if (!string.IsNullOrWhiteSpace(guest.Username))
            {
                username = guest.Username;
            }

            return username;
        }

        private static bool IsGuestIdentityValid(User guest)
        {
            return guest != null && guest.IdUser < UnassignedUserId &&
                !string.IsNullOrEmpty(guest.AccountSessionToken);
        }

        private void ExecuteSelectLanguage()
        {
            try
            {
                _navigationService.ShowDialog(ViewId.SelectLanguageDialog);
                _navigationService.NavigateTo(ViewId.HomeScreen);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogOpenLanguageSelectorError);
                _dialogService.ShowError(MessageCode.UnexpectedError);
            }
        }
    }
}
