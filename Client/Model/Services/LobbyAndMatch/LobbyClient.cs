using System;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ChatAccountBanNoticeContract = Model.GameServices.ChatAccountBanNotice;
using LobbyChatMessageSubmissionContract = Model.GameServices.LobbyChatMessageSubmission;
using LobbyChatMessageSubmissionOutcomeContract = Model.GameServices.LobbyChatMessageSubmissionOutcome;
using LobbyContract = Model.GameServices.Lobby;
using LobbyMessageContract = Model.GameServices.LobbyMessage;
using LobbyPlayerContract = Model.GameServices.LobbyPlayer;
using LobbyResultContract = Model.GameServices.LobbyResult;
using LobbySettingsContract = Model.GameServices.LobbySettings;

namespace Model.Services
{
    /// <summary>
    /// Manages client-side WCF duplex communication for lobby rooms and handles server push callbacks.
    /// </summary>
    [CallbackBehavior(ConcurrencyMode = ConcurrencyMode.Multiple, UseSynchronizationContext = false)]
    public sealed class LobbyClient : ILobbyClient, ILobbyServiceCallback
    {
        private const string ChannelDisconnectedTemplate = "Lobby duplex channel disconnected unexpectedly.";
        private const string MatchStartRejectedTemplate = "Match start rejected with {ExceptionType}.";
        private const string CreateLobbyOperationName = "CreateLobbyAsync";
        private const string UpdateLobbySettingsOperationName = "UpdateLobbySettingsAsync";
        private const string AuthorizeReentryOperationName = "AuthorizeKickedPlayerReentryAsync";
        private const string JoinLobbyOperationName = "JoinLobbyByCodeAsync";
        private const string LeaveLobbyOperationName = "LeaveLobbyAsync";
        private const string KickPlayerOperationName = "KickPlayerAsync";
        private const string SetPlayerReadyOperationName = "SetPlayerReadyStatusAsync";
        private const string SendChatMessageOperationName = "SendLobbyChatMessageAsync";
        private const string StartGameOperationName = "StartGameFromLobbyAsync";

        private readonly ILoggerService _logger;
        private readonly ILobbyClientDependencyFactory _dependencyFactory;
        private readonly IWcfFaultHandler _faultHandler;
        private readonly ILobbyMatchClient _matchClient;
        private ILobbyServiceClient _client;
        private bool _isLobbyClientDisposed;

        public LobbyClient(ILoggerService logger, ILobbyClientDependencyFactory dependencyFactory)
        {
            _logger = logger;
            _dependencyFactory = dependencyFactory;
            _faultHandler = _dependencyFactory.CreateFaultHandler(RaiseConnectionError);
            _matchClient = _dependencyFactory.CreateMatchClient(() => _client, EnsureClientIsOpen);
            _matchClient.MatchStateChanged += (_, e) => MatchStateChanged?.Invoke(this, e);
            InitializeClient();
        }

        public event EventHandler<LobbyStateChangedEventArgs> LobbyStateChanged;

        public event EventHandler<LobbyPlayerEventArgs> PlayerJoined;

        public event EventHandler<PlayerLeftEventArgs> PlayerLeft;

        public event EventHandler<PlayerReadinessChangedEventArgs> PlayerReadyStatusChanged;

        public event EventHandler<LobbyMessageEventArgs> ChatMessageReceived;

        public event EventHandler<ChatAccountBanAppliedEventArgs> ChatAccountBanApplied;

        public event EventHandler<GameStartedEventArgs> GameStarted;

        public event EventHandler<LobbyDisbandedEventArgs> LobbyDisbanded;

        public event EventHandler<MatchReturnedToLobbyEventArgs> MatchReturnedToLobby;

        public event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        public event EventHandler<MatchStateChangedEventArgs> MatchStateChanged;

        /// <summary>
        /// Sends an asynchronous request to create a new lobby room on the server.
        /// </summary>
        /// <param name="hostUserId">The unique identifier of the user hosting the lobby.</param>
        /// <param name="lobbySettings">The selected missions, capacity and privacy.</param>
        /// <returns>The <see cref="LobbyResult"/> from the server, or null if a network fault occurred.</returns>
        public async Task<LobbyResult> CreateLobbyAsync(int hostUserId, LobbySettings lobbySettings)
        {
            LobbySettingsContract requestedSettings = LobbyContractMapper.MapToContract(lobbySettings);
            LobbyResult result = await RequestLobbyAsync(() => _client.CreateLobbyAsync(hostUserId, requestedSettings),
                CreateLobbyOperationName);
            UserSession.Current.PreserveGuestIdentity(result);

            return result;
        }

        /// <inheritdoc />
        public Task<LobbyResult> UpdateLobbySettingsAsync(string lobbyCode, int requesterUserId,
            LobbySettings lobbySettings)
        {
            LobbySettingsContract requestedSettings = LobbyContractMapper.MapToContract(lobbySettings);
            return RequestLobbyAsync(
                () => _client.UpdateLobbySettingsAsync(lobbyCode, requesterUserId, requestedSettings),
                UpdateLobbySettingsOperationName);
        }

        /// <inheritdoc />
        public Task<LobbyResult> AuthorizeKickedPlayerReentryAsync(string lobbyCode, int hostUserId, int targetUserId)
        {
            return RequestLobbyAsync(
                () => _client.AuthorizeKickedPlayerReentryAsync(lobbyCode, hostUserId, targetUserId),
                AuthorizeReentryOperationName);
        }

        /// <summary>Raises the local event for a server-confirmed room snapshot.</summary>
        public void OnLobbyStateChanged(LobbyContract confirmedLobby)
        {
            Lobby lobby = LobbyContractMapper.MapLobby(confirmedLobby);
            LobbyStateChanged?.Invoke(this, new LobbyStateChangedEventArgs(lobby));
        }

        /// <summary>
        /// Sends an asynchronous request to join an existing lobby room using its invitation code.
        /// </summary>
        /// <param name="lobbyCode">The alphanumeric invitation code of the room.</param>
        /// <param name="userId">The unique identifier of the user attempting to join.</param>
        /// <returns>The <see cref="LobbyResult"/> from the server, or null if a network fault occurred.</returns>
        public async Task<LobbyResult> JoinLobbyByCodeAsync(string lobbyCode, int userId)
        {
            LobbyResult result = await RequestLobbyAsync(() => _client.JoinLobbyByCodeAsync(lobbyCode, userId),
                JoinLobbyOperationName);
            UserSession.Current.PreserveGuestIdentity(result);

            return result;
        }

        /// <summary>
        /// Notifies the server asynchronously that the specified user is leaving the lobby room.
        /// </summary>
        /// <param name="lobbyCode">The alphanumeric invitation code of the room.</param>
        /// <param name="userId">The unique identifier of the user leaving the room.</param>
        public Task LeaveLobbyAsync(string lobbyCode, int userId)
        {
            return ExecuteLobbyCommandAsync(() => _client.LeaveLobbyAsync(lobbyCode, userId), LeaveLobbyOperationName);
        }

        /// <summary>Requests removal through the existing authenticated lobby operation.</summary>
        public Task KickPlayerAsync(string lobbyCode, int hostUserId, int targetUserId)
        {
            return ExecuteLobbyCommandAsync(() => _client.KickPlayerByUserIdAsync(lobbyCode, hostUserId, targetUserId),
                KickPlayerOperationName);
        }

        /// <summary>
        /// Updates the readiness status of the specified user inside the lobby room asynchronously.
        /// </summary>
        /// <param name="lobbyCode">The alphanumeric invitation code of the room.</param>
        /// <param name="userId">The unique identifier of the user.</param>
        /// <param name="isReady">Indicates whether the user is marked as ready.</param>
        public Task SetPlayerReadyStatusAsync(string lobbyCode, int userId, bool isReady)
        {
            return ExecuteLobbyCommandAsync(() => _client.SetPlayerReadyStatusAsync(lobbyCode, userId, isReady),
                SetPlayerReadyOperationName);
        }

        /// <summary>Returns processing confirmation; retries must reuse the same submission identifier.</summary>
        public async Task<LobbyChatMessageSubmissionOutcome> SendLobbyChatMessageAsync(
            LobbyChatMessageSubmission chatMessageSubmission)
        {
            LobbyChatMessageSubmissionContract submission =
                LobbyChatContractMapper.MapToContract(chatMessageSubmission);
            LobbyChatMessageSubmissionOutcomeContract outcome = await ExecuteLobbyOperationAsync(
                () => _client.SendLobbyChatMessageAsync(submission), SendChatMessageOperationName);

            return LobbyChatContractMapper.MapSubmissionOutcome(outcome);
        }

        public Task<bool> IsGameStartedFromLobbyAsync(string lobbyCode, int hostUserId)
        {
            return ExecuteLobbyOperationAsync(() => IsMatchStartAcceptedAsync(lobbyCode, hostUserId),
                StartGameOperationName);
        }

        public void OnChatAccountBanApplied(ChatAccountBanNoticeContract chatAccountBanNotice)
        {
            ChatAccountBanNotice notice = LobbyChatContractMapper.MapAccountBanNotice(chatAccountBanNotice);
            ChatAccountBanApplied?.Invoke(this, new ChatAccountBanAppliedEventArgs(notice));
        }

        public void OnPlayerJoinedLobby(LobbyPlayerContract player)
        {
            PlayerJoined?.Invoke(this, new LobbyPlayerEventArgs(LobbyContractMapper.MapLobbyPlayer(player)));
        }

        public void OnPlayerLeftLobby(int userId, string reason)
        {
            PlayerLeft?.Invoke(this, new PlayerLeftEventArgs(userId, reason));
        }

        public void OnPlayerReadyStatusChanged(int userId, bool isReady)
        {
            PlayerReadyStatusChanged?.Invoke(this, new PlayerReadinessChangedEventArgs(userId, isReady));
        }

        public void OnReceiveLobbyChatMessage(LobbyMessageContract message)
        {
            if (message != null)
            {
                LobbyMessage publishedMessage = LobbyChatContractMapper.MapMessage(message);
                ChatMessageReceived?.Invoke(this, new LobbyMessageEventArgs(publishedMessage));
            }
        }

        public void OnGameStarting(int gameId)
        {
            GameStarted?.Invoke(this, new GameStartedEventArgs(gameId));
        }

        public void OnLobbyDisbanded(string reason)
        {
            LobbyDisbanded?.Invoke(this, new LobbyDisbandedEventArgs(reason));
        }

        public void OnMatchReturnedToLobby(LobbyContract lobby, int departedUserId)
        {
            _matchClient.ResetObservedMatch();
            Lobby updatedLobby = LobbyContractMapper.MapLobby(lobby);
            MatchReturnedToLobby?.Invoke(this, new MatchReturnedToLobbyEventArgs(updatedLobby, departedUserId));
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private async Task<bool> IsMatchStartAcceptedAsync(string lobbyCode, int hostUserId)
        {
            bool isStartAccepted = false;
            try
            {
                await _client.StartGameFromLobbyAsync(lobbyCode, hostUserId);
                isStartAccepted = true;
            }
            catch (FaultException ex)
            {
                _logger.Warning(MatchStartRejectedTemplate, ex.GetType().Name);
            }

            return isStartAccepted;
        }

        private async Task<LobbyResult> RequestLobbyAsync(Func<Task<LobbyResultContract>> request, string operationName)
        {
            LobbyResultContract result = await ExecuteLobbyOperationAsync(request, operationName);

            return LobbyContractMapper.MapLobbyResult(result);
        }

        private Task ExecuteLobbyCommandAsync(Func<Task> command, string operationName)
        {
            return ExecuteLobbyOperationAsync(() => WcfRequestRunner.IsCompletedAsync(command), operationName);
        }

        private Task<TResult> ExecuteLobbyOperationAsync<TResult>(Func<Task<TResult>> operation, string operationName)
        {
            return _faultHandler.ExecuteAsync(() => WcfRequestRunner.RunAsync(EnsureClientIsOpen, operation),
                operationName);
        }

        private void InitializeClient()
        {
            _client = _dependencyFactory.CreateServiceClient(this);
            _client.Faulted += OnLobbyChannelDisconnected;
            _client.Closed += OnLobbyChannelDisconnected;
        }

        private void OnLobbyChannelDisconnected(object sender, EventArgs e)
        {
            if (!_isLobbyClientDisposed)
            {
                _logger.Warning(ChannelDisconnectedTemplate);
                RaiseConnectionError(AuthenticationErrorType.CommunicationError);
            }
        }

        private void EnsureClientIsOpen()
        {
            ILobbyServiceClient currentClient = _client;
            bool shouldReinitialize = currentClient == null ||
                                      currentClient.State == CommunicationState.Faulted ||
                                      currentClient.State == CommunicationState.Closed;

            if (shouldReinitialize)
            {
                GameChannelCloser.ReleaseReplacedChannel(currentClient, OnLobbyChannelDisconnected, _logger);
                InitializeClient();
            }
        }

        private void Dispose(bool isDisposing)
        {
            _isLobbyClientDisposed = true;
            if (isDisposing)
            {
                _matchClient?.Dispose();
                GameChannelCloser.CloseChannel(_client, _logger);
                _client = null;
            }
        }

        private void RaiseConnectionError(AuthenticationErrorType errorType)
        {
            ConnectionErrorOccurred?.Invoke(this, new ConnectionErrorEventArgs(errorType));
        }

        public void OnMatchStateChanged(long matchStateVersion)
        {
            _matchClient.NotifyMatchStateChanged(matchStateVersion);
        }

        public bool IsMatchParticipantConnected(Guid matchId, int missionAttemptId)
        {
            return _matchClient.IsMatchParticipantConnected(matchId, missionAttemptId);
        }

        public Task<MissionPreparationConfirmation> IdentifyHeartNineOwnerAsync(
            HeartNineIdentificationSubmission submission, int participantUserId)
        {
            return _matchClient.IdentifyHeartNineOwnerAsync(submission, participantUserId);
        }

        public Task<MissionPreparationConfirmation> AssignMissionTrickDistributionAsync(
            MissionTrickDistributionSubmission submission, int participantUserId)
        {
            return _matchClient.AssignMissionTrickDistributionAsync(submission, participantUserId);
        }

        public Task<MissionPreparationConfirmation> AssignMissionRoleAsync(MissionRoleAssignmentSubmission submission,
            int participantUserId)
        {
            return _matchClient.AssignMissionRoleAsync(submission, participantUserId);
        }

        public Task<MissionPreparationConfirmation> RespondToBlindObjectivesAsync(
            BlindObjectiveResponseSubmission submission, int participantUserId)
        {
            return _matchClient.RespondToBlindObjectivesAsync(submission, participantUserId);
        }

        public Task<PlayerMatchSnapshot> GetPlayerMatchAsync(string lobbyCode, int participantUserId)
        {
            return _matchClient.GetPlayerMatchAsync(lobbyCode, participantUserId);
        }

        public Task<RadioCommunicationConfirmation> SubmitRadioCommunicationAsync(
            RadioCommunicationSubmission submission, int participantUserId)
        {
            return _matchClient.SubmitRadioCommunicationAsync(submission, participantUserId);
        }

        public Task<CardPlayDecision> PlayCardAsync(CardPlaySubmission cardPlaySubmission, int participantUserId)
        {
            return _matchClient.PlayCardAsync(cardPlaySubmission, participantUserId);
        }

        public Task<MissionObjectiveDraftDecision> ProcessObjectiveDraftActionAsync(
            MissionObjectiveDraftSubmission submission, int participantUserId)
        {
            return _matchClient.ProcessObjectiveDraftActionAsync(submission, participantUserId);
        }

        public Task<MissionRetryDecision> ConfirmMissionRetryAsync(MissionRetrySubmission submission,
            int participantUserId)
        {
            return _matchClient.ConfirmMissionRetryAsync(submission, participantUserId);
        }

        public Task<DistressSignalConfirmation> SubmitDistressSignalAsync(DistressSignalSubmission submission,
            int participantUserId)
        {
            return _matchClient.SubmitDistressSignalAsync(submission, participantUserId);
        }

        public Task<LeaveMatchConfirmation> LeaveMatchAsync(string lobbyCode, int participantUserId)
        {
            return _matchClient.LeaveMatchAsync(lobbyCode, participantUserId);
        }

        public Task<DepartureResolutionConfirmation> SubmitDepartureResolutionVoteAsync(
            DepartureResolutionVoteSubmission submission, int participantUserId)
        {
            return _matchClient.SubmitDepartureResolutionVoteAsync(submission, participantUserId);
        }
    }
}
