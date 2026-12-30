using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for configuring match rules, player limits, missions, and lobby privacy.
    /// </summary>
    public sealed class GameSettingsViewModel : ViewModelBase
    {
        private const int MinimumPlayerCount = 3;
        private const int MaximumPlayerCount = 4;
        private const int MinimumMissionCount = 1;
        private const int MaximumMissionCount = 50;
        private const int DefaultMissionCount = 5;
        private const string LogLobbyOperationUnavailable = "Lobby operation {Operation} failed: service unavailable.";
        private const string LogLobbyOperationRejected =
            "Lobby operation {Operation} rejected with FailureReason={FailureReason}.";
        private const string OperationCreateLobby = "CreateLobby";
        private const string OperationUpdateLobbySettings = "UpdateLobbySettings";

        private readonly IDialogService _dialogService;
        private readonly ILobbySession _lobbySession;
        private readonly IUserSession _userSession;
        private readonly ILoggerService _logger;
        private int _selectedPlayerCount;
        private int _selectedMissionCount;
        private bool _isPrivate;

        public GameSettingsViewModel(ViewModelUiContext uiServices, ILobbySession lobbySession)
        {
            _dialogService = uiServices.DialogService;
            _lobbySession = lobbySession;
            _userSession = uiServices.UserSession;
            _logger = uiServices.Logger;

            AvailablePlayerCounts = new List<int> { MinimumPlayerCount, MaximumPlayerCount };
            _selectedPlayerCount = MaximumPlayerCount;

            AvailableMissionCounts = new List<int>();
            for (int count = MinimumMissionCount; count <= MaximumMissionCount; count++)
            {
                AvailableMissionCounts.Add(count);
            }

            _selectedMissionCount = DefaultMissionCount;
            _isPrivate = true;
            LoadCurrentLobbyConfiguration();

            CloseCommand = new RelayCommand(ExecuteClose);
            ConfirmCommand = new AsyncRelayCommand(ExecuteConfirmAsync);
        }

        public event EventHandler<DialogResultEventArgs> RequestClose;

        public List<int> AvailablePlayerCounts { get; }

        public int SelectedPlayerCount
        {
            get => _selectedPlayerCount;
            set => SetProperty(ref _selectedPlayerCount, value);
        }

        public List<int> AvailableMissionCounts { get; }

        public int SelectedMissionCount
        {
            get => _selectedMissionCount;
            set => SetProperty(ref _selectedMissionCount, value);
        }

        public bool IsPrivate
        {
            get => _isPrivate;
            set
            {
                SetProperty(ref _isPrivate, value);
                OnPropertyChanged(nameof(IsPublic));
            }
        }

        public bool IsPublic
        {
            get => !IsPrivate;
            set => IsPrivate = !value;
        }

        public ICommand CloseCommand { get; }

        public ICommand ConfirmCommand { get; }

        private void ExecuteClose()
        {
            RequestClose?.Invoke(this, new DialogResultEventArgs(false));
        }

        private async Task ExecuteConfirmAsync()
        {
            if (_lobbySession.HasActiveLobby)
            {
                await UpdateCurrentLobbyAsync();
            }
            else
            {
                await CreateNewLobbyAsync();
            }
        }

        private void LoadCurrentLobbyConfiguration()
        {
            Lobby activeLobby = _lobbySession.CurrentLobby;
            if (activeLobby != null)
            {
                SelectedPlayerCount = activeLobby.PlayerLimit;
                SelectedMissionCount = activeLobby.TargetMissionCount;
                IsPrivate = activeLobby.IsPrivate;
            }
        }

        private LobbySettings BuildSelectedLobbySettings()
        {
            return new LobbySettings
            {
                PlayerLimit = (byte)SelectedPlayerCount,
                TargetMissionCount = (byte)SelectedMissionCount,
                IsPrivate = IsPrivate
            };
        }

        private async Task UpdateCurrentLobbyAsync()
        {
            LobbyResult configurationUpdate = await _lobbySession.Client.UpdateLobbySettingsAsync(
                _lobbySession.CurrentLobby.LobbyCode, _userSession.EnsureActiveUserId(),
                BuildSelectedLobbySettings());
            if (configurationUpdate?.IsSuccess == true && configurationUpdate.Lobby != null)
            {
                _lobbySession.SetLobby(configurationUpdate.Lobby);
                RequestClose?.Invoke(this, new DialogResultEventArgs(true));
            }
            else
            {
                ShowConfigurationRejection(configurationUpdate);
            }
        }

        private void ShowConfigurationRejection(LobbyResult configurationUpdate)
        {
            if (configurationUpdate != null)
            {
                _logger.Warning(LogLobbyOperationRejected, OperationUpdateLobbySettings,
                    configurationUpdate.FailureReason);
                int configurationErrorCode = ResolveConfigurationRejectionMessageCode(
                    configurationUpdate.FailureReason);
                _dialogService.ShowWarning(configurationErrorCode);
            }
            else
            {
                _logger.Error(LogLobbyOperationUnavailable, OperationUpdateLobbySettings);
                _dialogService.ShowError(MessageCode.ConnectionFailed);
            }
        }

        private static int ResolveConfigurationRejectionMessageCode(LobbyFailureReason failureReason)
        {
            int messageCode;
            switch (failureReason)
            {
                case LobbyFailureReason.HostRequired:
                    messageCode = MessageCode.LobbyHostRequired;
                    break;
                case LobbyFailureReason.LobbyInProgress:
                    messageCode = MessageCode.LobbyMatchInProgress;
                    break;
                default:
                    messageCode = MessageCode.LobbyConfigurationInvalid;
                    break;
            }

            return messageCode;
        }

        private async Task CreateNewLobbyAsync()
        {
            int hostUserId = _userSession.EnsureActiveUserId();

            LobbyResult result = await _lobbySession.Client.CreateLobbyAsync(
                hostUserId, BuildSelectedLobbySettings());

            if (result == null)
            {
                _logger.Error(LogLobbyOperationUnavailable, OperationCreateLobby);
                _dialogService.ShowError(MessageCode.ConnectionFailed);
            }
            else if (!result.IsSuccess || result.Lobby == null)
            {
                _logger.Warning(LogLobbyOperationRejected, OperationCreateLobby, result.FailureReason);
                _dialogService.ShowWarning(MessageCode.UnexpectedError);
            }
            else
            {
                _lobbySession.SetLobby(result.Lobby);
                RequestClose?.Invoke(this, new DialogResultEventArgs(true));
            }
        }
    }
}
