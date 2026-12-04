using System;
using System.Threading.Tasks;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// Coordinates application-level session cleanup when the main desktop window closes.
    /// </summary>
    public sealed class MainWindowViewModel : ViewModelBase
    {
        private const int GracefulDisconnectTimeoutMs = 500;
        private const string LogLeaveLobbyCommunicationFailure =
            "Communication error leaving LobbyCode={LobbyCode} during window close ({ExceptionType}).";
        private const string LogLeaveLobbyTimeout =
            "Timed out leaving LobbyCode={LobbyCode} during window close ({ExceptionType}).";

        private readonly ILoggerService _logger;
        private readonly ILobbySession _lobbySession;
        private readonly IUserSession _userSession;

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
        /// </summary>
        /// <param name="logger">The logger used to record graceful shutdown diagnostics.</param>
        /// <param name="lobbySession">The active client-side lobby session coordinator.</param>
        /// <param name="userSession">The active client-side user session.</param>
        public MainWindowViewModel(ILoggerService logger, ILobbySession lobbySession, IUserSession userSession)
        {
            _logger = logger;
            _lobbySession = lobbySession;
            _userSession = userSession;
        }

        public bool HasPendingLobbyDisconnect => _lobbySession.HasActiveLobby;

        /// <summary>
        /// Attempts a bounded asynchronous lobby exit before closing the main window.
        /// </summary>
        public async Task LeaveActiveLobbyBeforeCloseAsync()
        {
            if (_lobbySession.HasActiveLobby)
            {
                string lobbyCode = _lobbySession.CurrentLobby?.LobbyCode;
                int userId = _userSession.EnsureActiveUserId();

                if (!string.IsNullOrWhiteSpace(lobbyCode))
                {
                    Task leaveLobbyTask = LeaveActiveLobbySafelyAsync(lobbyCode, userId);
                    await Task.WhenAny(leaveLobbyTask, Task.Delay(GracefulDisconnectTimeoutMs));
                }

                _lobbySession.ClearLobby();
            }
        }

        private async Task LeaveActiveLobbySafelyAsync(string lobbyCode, int userId)
        {
            try
            {
                await _lobbySession.Client.LeaveLobbyAsync(lobbyCode, userId);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning(LogLeaveLobbyCommunicationFailure, lobbyCode, ex.GetType().Name);
            }
            catch (TimeoutException ex)
            {
                _logger.Warning(LogLeaveLobbyTimeout, lobbyCode, ex.GetType().Name);
            }
        }
    }
}
