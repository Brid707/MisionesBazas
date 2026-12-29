using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.Contracts;
using Services.DataContracts;
using Services.Mapping;
using Services.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;
using Contract = global::Services.DataContracts;

namespace Services.Services
{
    /// <summary>
    /// WCF service implementation for managing multiplayer lobby rooms and dispatching real-time callbacks.
    /// </summary>
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Reentrant)]
    public sealed class LobbyService : ILobbyService, IMatchPresenceNotificationPort
    {
        private const string PlayerLeftReason = "Player left the lobby.";
        private const string PlayerKickedReason = "Player was kicked by the host.";
        private const string ReasonConnectionLost = "ConnectionLost";
        private const string ReasonParticipantRemoved = "ParticipantRemoved";

        private const string FaultLobbyHostRequired = "LobbyHostRequired";
        private const string FaultMatchUnavailable = "MatchUnavailable";
        private const string FaultMatchStartRejected = "MatchStartRejected";
        private const string FaultInvalidSubmission = "InvalidSubmission";
        private const string FaultParticipantNotAllowed = "ParticipantNotAllowed";

        private const string LobbyCallbackChannelClosedTemplate =
            "Lobby callback channel closed for participant {UserId} in room {LobbyCode}.";
        private const string LobbyCallbackTimeoutTemplate =
            "Lobby callback timed out for participant {UserId} in room {LobbyCode}.";
        private const string LobbyCallbackCommunicationFaultedTemplate =
            "Lobby callback communication faulted for participant {UserId} in room {LobbyCode}.";

        private const string ChatStorageFailureTemplate =
            "Storage error occurred during chat message submission for room {LobbyCode}.";
        private const string ChatSubmissionInvalidTemplate =
            "Invalid chat submission arguments for room {LobbyCode}.";

        private const string BanCallbackCommunicationFaultedTemplate =
            "Account ban notification callback faulted.";
        private const string BanCallbackTimeoutTemplate =
            "Account ban notification callback timed out.";

        private const string MatchStartupPersistenceFailureTemplate =
            "Match startup rejected due to storage failure in room {LobbyCode}.";
        private const string MatchAccessRejectedTemplate =
            "Match access rejected for participant {UserId} in room {LobbyCode}.";

        private const byte UnspecifiedSettingValue = 0;
        private const int UnassignedUserId = 0;
        private const int MaximumMatchActionMessagesPerSecond = 8;

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly ILobbyChatMessageUseCase _lobbyChatMessageUseCase;
        private readonly IAccountAccessPolicy _accountAccessPolicy;
        private readonly IGuestParticipantCredentialRegistry _guestCredentialRegistry;
        private readonly ILoggerService _logger;

        private readonly LobbyDistressSignalService _distressSignalService;
        private readonly LobbyMatchDepartureService _matchDepartureService;
        private readonly LobbyMatchGameplayService _matchGameplayService;
        private readonly LobbyMissionRetryService _missionRetryService;
        private readonly LobbyObjectiveDraftService _objectiveDraftService;
        private readonly LobbyRadioCommunicationService _radioCommunicationService;
        private readonly LobbySpecialPreparationService _specialPreparationService;

        private readonly object _matchActionRequestGate = new object();
        private MatchActionRequestBudget _matchActionSessionBudget;

        public LobbyService(LobbyServiceDependencyContext dependencies, ILoggerService logger)
        {
            _lobbyUseCase = dependencies.LobbyUseCase;
            _lobbyChatMessageUseCase = dependencies.ChatMessageUseCase;
            _accountAccessPolicy = dependencies.AccountAccessPolicy;
            _guestCredentialRegistry = dependencies.GuestCredentialRegistry;
            _logger = logger;

            var actionCallbacks = new LobbyMatchActionCallbackSet
            {
                BroadcastMatchStateChanged = PublishMatchStateChange,
                EnsureSessionBudget = EnsureMatchActionSessionBudget,
                EnsureParticipantAllowed = EnsureMatchParticipantAllowed
            };
            var operationExecutor = new MatchOperationExecutor(_logger);
            _distressSignalService = new LobbyDistressSignalService(_lobbyUseCase, actionCallbacks, operationExecutor);
            _matchDepartureService = new LobbyMatchDepartureService(_lobbyUseCase, new LobbyMatchDepartureCallbackSet
            {
                BroadcastMatchStateChanged = PublishMatchStateChange,
                EnsureSessionBudget = EnsureMatchActionSessionBudget,
                EnsureParticipantAllowed = EnsureMatchParticipantAllowed,
                ForgetCallbackRoom = ForgetCallbackRoom,
                NotifyMatchReturnedToLobby = NotifyMatchReturnedToLobby,
                PublishLobbyState = PublishLobbyState,
                UnregisterParticipantCallback = UnregisterCallback
            }, operationExecutor);
            _matchGameplayService = new LobbyMatchGameplayService(_lobbyUseCase, actionCallbacks, operationExecutor);
            _missionRetryService = new LobbyMissionRetryService(_lobbyUseCase, actionCallbacks, operationExecutor);
            _objectiveDraftService = new LobbyObjectiveDraftService(_lobbyUseCase, actionCallbacks);
            _radioCommunicationService = new LobbyRadioCommunicationService(_lobbyUseCase, actionCallbacks,
                operationExecutor);
            _specialPreparationService = new LobbySpecialPreparationService(_lobbyUseCase, actionCallbacks,
                operationExecutor);
        }

        private static ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>> RoomCallbacks =>
            LobbyCallbackRegistry.Shared.Rooms;

        public LobbyResult UpdateLobbySettings(string lobbyCode, int requesterUserId,
            LobbyConfigurationRequest settings)
        {
            EnsureParticipantOperationAllowed(requesterUserId);
            EnsureRegisteredRoomChannel(lobbyCode, requesterUserId);
            LobbyActionOutcome configurationUpdate = _lobbyUseCase.UpdateLobbySettings(lobbyCode, requesterUserId,
                MapLobbyConfiguration(settings));

            if (configurationUpdate.IsSuccess)
            {
                PublishLobbyState(configurationUpdate);
            }

            return MapToLobbyResult(configurationUpdate);
        }

        private static LobbyConfiguration MapLobbyConfiguration(LobbyConfigurationRequest settings)
        {
            return new LobbyConfiguration
            {
                TargetMissionCount = settings?.TargetMissionCount ?? UnspecifiedSettingValue,
                PlayerLimit = settings?.PlayerLimit ?? UnspecifiedSettingValue,
                IsPrivate = settings?.IsPrivate ?? true
            };
        }

        private static void EnsureRegisteredRoomChannel(string lobbyCode, int requesterUserId)
        {
            ILobbyCallback requesterCallback = null;
            bool hasRegisteredChannel = RoomCallbacks.TryGetValue(NormalizeRoomKey(lobbyCode),
                out ConcurrentDictionary<int, ILobbyCallback> participants) &&
                participants.TryGetValue(requesterUserId, out requesterCallback);
            IContextChannel callbackChannel = requesterCallback as IContextChannel;

            if (!hasRegisteredChannel || callbackChannel?.SessionId != OperationContext.Current?.SessionId)
            {
                throw new FaultException(FaultLobbyHostRequired);
            }
        }

        private void PublishLobbyState(LobbyActionOutcome lobbyActionOutcome)
        {
            Lobby confirmedLobby = MapToLobbyResult(lobbyActionOutcome).Lobby;

            if (confirmedLobby != null)
            {
                BroadcastToRoom(confirmedLobby.LobbyCode, null,
                    callback => callback.OnLobbyStateChanged(confirmedLobby));
            }
        }

        private void ObserveParticipantChannel(ILobbyCallback callback)
        {
            ICommunicationObject participantChannel = callback as ICommunicationObject;

            if (participantChannel != null)
            {
                participantChannel.Closed += OnParticipantChannelDisconnected;
                participantChannel.Faulted += OnParticipantChannelDisconnected;
            }
        }

        private void OnParticipantChannelDisconnected(object sender, EventArgs e)
        {
            foreach (KeyValuePair<string, ConcurrentDictionary<int, ILobbyCallback>> room
                in RoomCallbacks.ToArray())
            {
                RemoveMatchingDisconnectedChannel(room, sender);
            }
        }

        private void RemoveMatchingDisconnectedChannel(KeyValuePair<string, ConcurrentDictionary<int, ILobbyCallback>>
            room, object disconnectedChannel)
        {
            foreach (KeyValuePair<int, ILobbyCallback> participant in room.Value.ToArray())
            {
                if (ReferenceEquals(participant.Value, disconnectedChannel))
                {
                    HandleParticipantChannelLoss(room.Key, participant.Key, participant.Value);
                }
            }
        }

        private void HandleParticipantChannelLoss(string lobbyCode, int participantUserId, ILobbyCallback callback)
        {
            if (RoomCallbacks.TryGetValue(NormalizeRoomKey(lobbyCode),
                out ConcurrentDictionary<int, ILobbyCallback> participants))
            {
                RemoveCurrentDisconnectedChannel(participants, participantUserId, callback);
            }
        }

        private void RemoveCurrentDisconnectedChannel(ConcurrentDictionary<int, ILobbyCallback> participants,
            int participantUserId, ILobbyCallback callback)
        {
            bool hasRemovedCurrentChannel;

            lock (LobbyMatchPresence.RegistryGate)
            {
                hasRemovedCurrentChannel = ((ICollection<KeyValuePair<int, ILobbyCallback>>)participants)
                    .Remove(new KeyValuePair<int, ILobbyCallback>(participantUserId, callback));
                if (hasRemovedCurrentChannel)
                {
                    LobbyMatchPresence.MarkConnectionsChanged(FindCallbackRoomCode(participants));
                }
            }

            if (hasRemovedCurrentChannel)
            {
                string lobbyCode = FindCallbackRoomCode(participants);
                LobbyActionOutcome participantDeparture = _lobbyUseCase.DisconnectLobbyParticipant(
                    lobbyCode, participantUserId);
                NotifyPlayerDeparture(participantDeparture, participantUserId, ReasonConnectionLost);
            }
        }

        private static string FindCallbackRoomCode(ConcurrentDictionary<int, ILobbyCallback> participants)
        {
            return RoomCallbacks.FirstOrDefault(room => ReferenceEquals(room.Value, participants)).Key ??
                string.Empty;
        }

        public LobbyResult CreateLobby(int hostUserId, LobbyConfigurationRequest settings)
        {
            GuestParticipantCredential guestCredential = AuthenticateRoomEntry(hostUserId);
            int participantUserId = guestCredential?.GuestUserId ?? hostUserId;
            LobbyActionOutcome lobbyActionOutcome = _lobbyUseCase.CreateLobby(participantUserId,
                MapLobbyConfiguration(settings));

            if (lobbyActionOutcome.IsSuccess && lobbyActionOutcome.Lobby != null)
            {
                RegisterCurrentCallback(lobbyActionOutcome.Lobby.LobbyCode, participantUserId);
            }

            return MapToEntryDecision(lobbyActionOutcome, guestCredential);
        }

        public LobbyResult JoinLobbyByCode(string lobbyCode, int userId)
        {
            GuestParticipantCredential guestCredential = AuthenticateRoomEntry(userId);
            int participantUserId = guestCredential?.GuestUserId ?? userId;
            LobbyActionOutcome lobbyActionOutcome = _lobbyUseCase.JoinLobby(lobbyCode, participantUserId);

            if (lobbyActionOutcome.IsSuccess && lobbyActionOutcome.Lobby != null &&
                lobbyActionOutcome.AffectedPlayer != null)
            {
                HandlePostJoinNotifications(lobbyActionOutcome, participantUserId);
            }

            return MapToEntryDecision(lobbyActionOutcome, guestCredential);
        }

        /// <summary>
        /// Validates an account or identifies a guest only by the session token; the identifier claimed by a guest is
        /// ignored.
        /// </summary>
        /// <param name="requestedUserId">Identifier sent by the client; only accounts have a positive one.</param>
        /// <returns>The guest credential, or null when the request belongs to an account.</returns>
        /// <exception cref="FaultException">
        /// Thrown when the account session is not valid or no more guest identities can be issued.
        /// </exception>
        private GuestParticipantCredential AuthenticateRoomEntry(int requestedUserId)
        {
            GuestParticipantCredential guestCredential = null;

            if (requestedUserId > UnassignedUserId)
            {
                EnsureParticipantOperationAllowed(requestedUserId);
            }
            else
            {
                guestCredential = _guestCredentialRegistry.ResolveOrIssueCredential(
                    AccountSessionHeader.ReadCurrentAccountSessionToken());
            }

            return guestCredential;
        }

        private LobbyResult MapToEntryDecision(LobbyActionOutcome lobbyActionOutcome,
            GuestParticipantCredential guestCredential)
        {
            LobbyResult entryDecision = MapToLobbyResult(lobbyActionOutcome);

            if (guestCredential != null)
            {
                entryDecision.GuestUserId = guestCredential.GuestUserId;
                entryDecision.GuestSessionToken = guestCredential.Value;
            }

            return entryDecision;
        }

        private void HandlePostJoinNotifications(LobbyActionOutcome joinOutcome, int joinedUserId)
        {
            string canonicalCode = joinOutcome.Lobby.LobbyCode;
            RegisterCurrentCallback(canonicalCode, joinedUserId);

            if (joinOutcome.Lobby.IsInGame)
            {
                PublishInGameReconnectionIfChanged(canonicalCode, joinedUserId);
            }
            else
            {
                LobbyPlayer joinedPlayer = MapToPlayerDto(joinOutcome.AffectedPlayer);
                BroadcastToRoom(canonicalCode, joinedUserId, callback => callback.OnPlayerJoinedLobby(joinedPlayer));
                PublishLobbyState(joinOutcome);
            }
        }

        private void PublishInGameReconnectionIfChanged(string lobbyCode, int participantUserId)
        {
            MatchReconnectionCommit matchReconnectionCommit = _lobbyUseCase.Match?.MarkParticipantReconnected(
                lobbyCode, participantUserId);
            if (matchReconnectionCommit != null && matchReconnectionCommit.HasStateChanged)
            {
                PublishMatchStateChange(lobbyCode, matchReconnectionCommit.CommittedMatchStateVersion);
            }
        }

        public void LeaveLobby(string lobbyCode, int userId)
        {
            EnsureParticipantOperationAllowed(userId);
            LeaveLobbyAndNotify(lobbyCode, userId);
        }

        public void KickPlayerByUserId(string lobbyCode, int hostUserId, int targetUserId)
        {
            EnsureParticipantOperationAllowed(hostUserId);
            EnsureRegisteredRoomChannel(lobbyCode, hostUserId);
            LobbyActionOutcome lobbyActionOutcome = _lobbyUseCase.KickPlayer(lobbyCode, hostUserId, targetUserId);

            if (lobbyActionOutcome.IsSuccess)
            {
                BroadcastToRoom(lobbyCode, excludedUserId: null, callback => callback.OnPlayerLeftLobby(targetUserId,
                    PlayerKickedReason));
                UnregisterCallback(lobbyCode, targetUserId);
                PublishLobbyState(lobbyActionOutcome);
            }
        }

        /// <summary>Authenticates the current host before restoring a removed player's room access.</summary>
        public LobbyResult AuthorizeKickedPlayerReentry(string lobbyCode, int hostUserId, int targetUserId)
        {
            EnsureParticipantOperationAllowed(hostUserId);
            EnsureRegisteredRoomChannel(lobbyCode, hostUserId);
            LobbyActionOutcome reentryAuthorization = _lobbyUseCase.AuthorizeKickedPlayerReentry(lobbyCode, hostUserId,
                targetUserId);

            return MapToLobbyResult(reentryAuthorization);
        }

        public void SetPlayerReadyStatus(string lobbyCode, int userId, bool isReady)
        {
            EnsureParticipantOperationAllowed(userId);
            LobbyActionOutcome lobbyActionOutcome = _lobbyUseCase.UpdatePlayerReadiness(lobbyCode, userId, isReady);

            if (lobbyActionOutcome.IsSuccess)
            {
                BroadcastToRoom(lobbyCode, excludedUserId: null, callback => callback.OnPlayerReadyStatusChanged(
                    userId, isReady));
                PublishLobbyState(lobbyActionOutcome);
            }
        }

        public LobbyChatMessageSubmissionOutcome SendLobbyChatMessage(LobbyChatMessageSubmission chatMessageSubmission)
        {
            LobbyChatMessageSubmissionOutcome chatMessageSubmissionOutcome;

            try
            {
                chatMessageSubmissionOutcome = ProcessAuthenticatedChatMessage(chatMessageSubmission);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, ChatStorageFailureTemplate, chatMessageSubmission?.LobbyCode);
                chatMessageSubmissionOutcome = LobbyChatMessageSubmissionOutcome.CreateRejected(Guid.Empty,
                    LobbyChatMessageRejectionReason.ChatStorageUnavailable);
            }
            catch (ArgumentException)
            {
                _logger.Warning(ChatSubmissionInvalidTemplate, chatMessageSubmission?.LobbyCode);
                chatMessageSubmissionOutcome = LobbyChatMessageSubmissionOutcome.CreateRejected(Guid.Empty,
                    LobbyChatMessageRejectionReason.InvalidChatMessage);
            }

            return chatMessageSubmissionOutcome;
        }

        private LobbyChatMessageSubmissionOutcome ProcessAuthenticatedChatMessage(LobbyChatMessageSubmission
            chatMessageSubmission)
        {
            LobbyChatMessageSubmissionOutcome chatMessageSubmissionOutcome;
            int authenticatedAccountUserId = _accountAccessPolicy.ResolveAllowedAccountUserId(
                AccountSessionHeader.ReadCurrentAccountSessionToken());

            if (chatMessageSubmission != null && authenticatedAccountUserId > 0)
            {
                string participantUsername = _lobbyUseCase.GetParticipantUsername(
                    chatMessageSubmission.LobbyCode, authenticatedAccountUserId);
                chatMessageSubmissionOutcome = string.IsNullOrEmpty(participantUsername)
                    ? LobbyChatMessageSubmissionOutcome.CreateRejected(chatMessageSubmission.ChatMessageSubmissionId,
                        LobbyChatMessageRejectionReason.ChatParticipantNotInLobby)
                    : ProcessParticipantChatMessage(chatMessageSubmission, authenticatedAccountUserId,
                        participantUsername);
            }
            else
            {
                chatMessageSubmissionOutcome = LobbyChatMessageSubmissionOutcome.CreateRejected(Guid.Empty,
                    LobbyChatMessageRejectionReason.ChatAuthenticationRequired);
            }

            return chatMessageSubmissionOutcome;
        }

        private LobbyChatMessageSubmissionOutcome ProcessParticipantChatMessage(LobbyChatMessageSubmission
            chatMessageSubmission, int authenticatedAccountUserId, string participantUsername)
        {
            LobbyChatMessageProcessing chatMessageProcessing = _lobbyChatMessageUseCase.ProcessChatMessage(
                new AuthenticatedChatMessageSubmission
                {
                    AccountUserId = authenticatedAccountUserId,
                    ChatMessageSubmissionId = chatMessageSubmission.ChatMessageSubmissionId,
                    LobbyCode = chatMessageSubmission.LobbyCode,
                    OriginalChatMessageText = chatMessageSubmission.OriginalChatMessageText
                });
            LobbyChatMessageSubmissionOutcome chatMessageSubmissionOutcome = MapChatSubmissionOutcome(
                chatMessageSubmission, chatMessageProcessing);

            if (chatMessageSubmissionOutcome.ChatAccountBanNotice != null)
            {
                RemoveBannedAccountFromLobbies(authenticatedAccountUserId,
                    chatMessageSubmissionOutcome.ChatAccountBanNotice);
            }
            else if (chatMessageProcessing.CanPublishChatMessage && chatMessageSubmissionOutcome.IsChatMessageAccepted)
            {
                LobbyMessage publishedChatMessage = new LobbyMessage
                {
                    SenderUserId = authenticatedAccountUserId,
                    SenderUsername = participantUsername,
                    Message = chatMessageProcessing.CensoredChatMessageText,
                    SentAt = DateTime.UtcNow
                };
                BroadcastToRoom(chatMessageSubmission.LobbyCode, null, participantCallback =>
                    participantCallback.OnReceiveLobbyChatMessage(publishedChatMessage));
            }

            return chatMessageSubmissionOutcome;
        }

        private static LobbyChatMessageSubmissionOutcome MapChatSubmissionOutcome(LobbyChatMessageSubmission
            chatMessageSubmission, LobbyChatMessageProcessing chatMessageProcessing)
        {
            ChatInfractionRecord recordedInfraction = chatMessageProcessing.RecordedChatInfraction;
            Guid submissionId = chatMessageSubmission.ChatMessageSubmissionId;
            LobbyChatMessageRejectionReason rejectionReason = LobbyChatMessageRejectionMapper.MapRejectionReason(
                chatMessageProcessing.ChatMessageRejectionReason);
            LobbyChatMessageSubmissionOutcome chatMessageSubmissionOutcome;

            if (recordedInfraction == null)
            {
                chatMessageSubmissionOutcome = LobbyChatMessageSubmissionOutcome.CreateRejected(submissionId,
                    rejectionReason);
            }
            else
            {
                chatMessageSubmissionOutcome = LobbyChatMessageSubmissionOutcome.CreateEvaluated(rejectionReason,
                    CreateChatInfractionNotice(submissionId, recordedInfraction),
                    recordedInfraction.IsRepeatedChatMessageSubmission);
                if (recordedInfraction.IsAccountBanned)
                {
                    chatMessageSubmissionOutcome.AttachAccountBan(CreateChatAccountBanNotice(submissionId,
                        recordedInfraction));
                }
            }

            return chatMessageSubmissionOutcome;
        }

        private static ChatInfractionNotice CreateChatInfractionNotice(Guid chatMessageSubmissionId,
            ChatInfractionRecord recordedInfraction)
        {
            return new ChatInfractionNotice
            {
                ChatMessageSubmissionId = chatMessageSubmissionId,
                CurrentMessageInfractionPoints = recordedInfraction.CurrentMessageInfractionPoints,
                AccumulatedChatInfractionPoints = recordedInfraction.AccumulatedChatInfractionPoints,
                ChatInfractionPointThreshold = recordedInfraction.ChatInfractionPointThreshold,
                RemainingChatInfractionPointsBeforeBan = recordedInfraction.RemainingChatInfractionPointsBeforeBan,
                ThreateningChatMessageCount = recordedInfraction.ThreateningChatMessageCount
            };
        }

        private static ChatAccountBanNotice CreateChatAccountBanNotice(Guid chatMessageSubmissionId,
            ChatInfractionRecord recordedInfraction)
        {
            ChatAccountBanType chatAccountBanType = recordedInfraction.IsPermanentBan
                ? ChatAccountBanType.Permanent
                : ChatAccountBanType.Temporary;

            return new ChatAccountBanNotice
            {
                ChatMessageSubmissionId = chatMessageSubmissionId,
                ChatAccountBanType = chatAccountBanType,
                EvaluatedAtUtc = recordedInfraction.EvaluatedAtUtc,
                ChatAccountBanEndsAtUtc = recordedInfraction.ChatAccountBanEndsAtUtc
            };
        }

        private void RemoveBannedAccountFromLobbies(int accountUserId, ChatAccountBanNotice chatAccountBanNotice)
        {
            _accountAccessPolicy.RevokeAccountSessions(accountUserId);
            foreach (KeyValuePair<string, ConcurrentDictionary<int, ILobbyCallback>> lobbyCallbacks in RoomCallbacks)
            {
                if (lobbyCallbacks.Value.TryGetValue(accountUserId, out ILobbyCallback accountCallback))
                {
                    LobbyActionOutcome accountDepartureOutcome = _lobbyUseCase.LeaveLobby(
                        lobbyCallbacks.Key, accountUserId);
                    UnregisterCallback(lobbyCallbacks.Key, accountUserId);
                    NotifyAccountBanSafely(accountCallback, chatAccountBanNotice);
                    NotifyRoomOrMatchDeparture(lobbyCallbacks.Key, accountDepartureOutcome, accountUserId);
                }
            }
        }

        private void NotifyAccountBanSafely(ILobbyCallback accountCallback, ChatAccountBanNotice chatAccountBanNotice)
        {
            try
            {
                accountCallback.OnChatAccountBanApplied(chatAccountBanNotice);
            }
            catch (CommunicationException)
            {
                _logger.Warning(BanCallbackCommunicationFaultedTemplate);
            }
            catch (TimeoutException)
            {
                _logger.Warning(BanCallbackTimeoutTemplate);
            }
        }

        private void EnsureParticipantOperationAllowed(int participantUserId)
        {
            string sessionToken = AccountSessionHeader.ReadCurrentAccountSessionToken();

            if (participantUserId < UnassignedUserId)
            {
                if (_guestCredentialRegistry.ResolveGuestUserId(sessionToken) != participantUserId)
                {
                    throw new FaultException(FaultParticipantNotAllowed);
                }
            }
            else if (!_accountAccessPolicy.IsAccountOperationAllowed(participantUserId, sessionToken))
            {
                throw new FaultException(ChatMessageRejectionReason.ChatAuthenticationRequired.ToString());
            }
        }

        public void StartGameFromLobby(string lobbyCode, int hostUserId)
        {
            EnsureParticipantOperationAllowed(hostUserId);
            EnsureRegisteredRoomChannel(lobbyCode, hostUserId);
            LobbyMatchStartOutcome startOutcome;

            try
            {
                startOutcome = _lobbyUseCase.StartMatchFromLobby(lobbyCode, hostUserId);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, MatchStartupPersistenceFailureTemplate, lobbyCode);
                throw new FaultException(FaultMatchUnavailable);
            }

            if (startOutcome.IsStarted)
            {
                BroadcastToRoom(lobbyCode, excludedUserId: null,
                    callback => callback.OnGameStarting(startOutcome.GameId));
            }
            else
            {
                throw new FaultException(FaultMatchStartRejected);
            }
        }

        private void NotifyRoomOrMatchDeparture(string lobbyCode, LobbyActionOutcome lobbyActionOutcome, int userId)
        {
            if (lobbyActionOutcome.IsSuccess && lobbyActionOutcome.Lobby != null)
            {
                bool isMatchRoom = lobbyActionOutcome.Lobby.IsInGame ||
                    lobbyActionOutcome.IsRoomDisbanded;

                if (isMatchRoom)
                {
                    MatchDepartureOutcome matchDepartureOutcome = _matchDepartureService.HandleImplicitMatchLeave(
                        lobbyCode, lobbyActionOutcome, userId);

                    if (!matchDepartureOutcome.IsProcessed || lobbyActionOutcome.IsRoomDisbanded)
                    {
                        NotifyPlayerDeparture(lobbyActionOutcome, userId, PlayerLeftReason);
                    }
                }
                else
                {
                    NotifyPlayerDeparture(lobbyActionOutcome, userId, PlayerLeftReason);
                }
            }
        }

        private void NotifyMatchReturnedToLobby(LobbyActionOutcome lobbyReturnOutcome, int departedUserId)
        {
            if (lobbyReturnOutcome.Lobby != null && lobbyReturnOutcome.IsSuccess)
            {
                string lobbyCode = lobbyReturnOutcome.Lobby.LobbyCode;

                if (lobbyReturnOutcome.IsRoomDisbanded)
                {
                    ForgetCallbackRoom(lobbyCode);
                }
                else
                {
                    Lobby confirmedLobby = MapToLobbyResult(lobbyReturnOutcome).Lobby;
                    BroadcastToRoom(lobbyCode, null,
                        callback => callback.OnMatchReturnedToLobby(confirmedLobby, departedUserId));
                }
            }
        }

        private static void ForgetCallbackRoom(string lobbyCode)
        {
            lock (LobbyMatchPresence.RegistryGate)
            {
                RoomCallbacks.TryRemove(NormalizeRoomKey(lobbyCode),
                    out ConcurrentDictionary<int, ILobbyCallback> _);
                LobbyMatchPresence.ForgetRoom(NormalizeRoomKey(lobbyCode));
            }
        }

        private void NotifyPlayerDeparture(LobbyActionOutcome participantDeparture, int userId, string departureReason)
        {
            if (participantDeparture.Lobby != null && participantDeparture.IsSuccess)
            {
                PublishParticipantDeparture(participantDeparture, userId, departureReason);
            }
        }

        private void PublishParticipantDeparture(LobbyActionOutcome participantDeparture, int userId,
            string departureReason)
        {
            string lobbyCode = participantDeparture.Lobby.LobbyCode;

            if (participantDeparture.IsRoomDisbanded)
            {
                ForgetCallbackRoom(lobbyCode);
            }
            else
            {
                BroadcastToRoom(lobbyCode, userId, callback => callback.OnPlayerLeftLobby(userId, departureReason));
                PublishLobbyState(participantDeparture);
            }
        }

        private void RegisterCurrentCallback(string lobbyCode, int userId)
        {
            OperationContext context = OperationContext.Current;
            ILobbyCallback callback = context != null
                ? context.GetCallbackChannel<ILobbyCallback>()
                : null;

            if (callback != null)
            {
                string roomKey = NormalizeRoomKey(lobbyCode);
                ConcurrentDictionary<int, ILobbyCallback> participants = RoomCallbacks.GetOrAdd(roomKey,
                    _ => new ConcurrentDictionary<int, ILobbyCallback>());
                lock (LobbyMatchPresence.RegistryGate)
                {
                    bool hasNewChannel = !participants.TryGetValue(userId, out ILobbyCallback previousCallback) ||
                        !ReferenceEquals(previousCallback, callback);
                    participants[userId] = callback;
                    if (hasNewChannel)
                    {
                        LobbyMatchPresence.MarkConnectionsChanged(roomKey);
                    }

                    LobbyMatchPresence.Touch(roomKey, callback, context.SessionId);
                }

                ObserveParticipantChannel(callback);
            }
        }

        private static void UnregisterCallback(string lobbyCode, int userId)
        {
            string roomKey = NormalizeRoomKey(lobbyCode);
            if (RoomCallbacks.TryGetValue(roomKey, out ConcurrentDictionary<int, ILobbyCallback> participants))
            {
                lock (LobbyMatchPresence.RegistryGate)
                {
                    if (participants.TryRemove(userId, out ILobbyCallback _))
                    {
                        LobbyMatchPresence.MarkConnectionsChanged(roomKey);
                    }
                }
            }
        }

        public void PublishMatchStateChange(string lobbyCode, long matchStateVersion)
        {
            BroadcastToRoom(lobbyCode, null, callback => callback.OnMatchStateChanged(matchStateVersion));
        }

        private void BroadcastToRoom(string lobbyCode, int? excludedUserId, Action<ILobbyCallback> notificationAction)
        {
            string roomKey = NormalizeRoomKey(lobbyCode);

            if (RoomCallbacks.TryGetValue(roomKey, out ConcurrentDictionary<int, ILobbyCallback> participants))
            {
                foreach (KeyValuePair<int, ILobbyCallback> entry in participants.ToArray())
                {
                    bool shouldNotify = !excludedUserId.HasValue || entry.Key != excludedUserId.Value;

                    if (shouldNotify)
                    {
                        TryInvokeCallback(participants, entry, notificationAction);
                    }
                }
            }
        }

        private void TryInvokeCallback(ConcurrentDictionary<int, ILobbyCallback> participants,
            KeyValuePair<int, ILobbyCallback> entry, Action<ILobbyCallback> notificationAction)
        {
            string roomCode = FindCallbackRoomCode(participants);

            try
            {
                ICommunicationObject communicationChannel = entry.Value as ICommunicationObject;
                bool isChannelOpen = communicationChannel == null ||
                    communicationChannel.State == CommunicationState.Opened;

                if (isChannelOpen)
                {
                    notificationAction(entry.Value);
                }
                else
                {
                    _logger.Warning(LobbyCallbackChannelClosedTemplate, entry.Key, roomCode);
                    HandleParticipantChannelLoss(roomCode, entry.Key, entry.Value);
                }
            }
            catch (TimeoutException)
            {
                _logger.Warning(LobbyCallbackTimeoutTemplate, entry.Key, roomCode);
                HandleParticipantChannelLoss(roomCode, entry.Key, entry.Value);
            }
            catch (CommunicationException)
            {
                _logger.Warning(LobbyCallbackCommunicationFaultedTemplate, entry.Key, roomCode);
                HandleParticipantChannelLoss(roomCode, entry.Key, entry.Value);
            }
        }

        private static string NormalizeRoomKey(string lobbyCode)
        {
            return string.IsNullOrWhiteSpace(lobbyCode)
                ? string.Empty
                : lobbyCode.Trim().ToUpperInvariant();
        }

        private LobbyResult MapToLobbyResult(LobbyActionOutcome lobbyActionOutcome)
        {
            Lobby mappedLobby = null;

            if (lobbyActionOutcome.Lobby != null)
            {
                mappedLobby = new Lobby
                {
                    LobbyCode = lobbyActionOutcome.Lobby.LobbyCode,
                    HostUserId = lobbyActionOutcome.Lobby.HostUserId,
                    TargetMissionCount = lobbyActionOutcome.Lobby.TargetMissionCount,
                    PlayerLimit = lobbyActionOutcome.Lobby.PlayerLimit,
                    Status = lobbyActionOutcome.Lobby.Status,
                    IsPrivate = lobbyActionOutcome.Lobby.IsPrivate,
                    IsChatSendingAvailable = _lobbyChatMessageUseCase.IsChatSendingAvailable,
                    StateVersion = lobbyActionOutcome.Lobby.StateVersion,
                    Players = lobbyActionOutcome.Lobby.Players.Select(MapToPlayerDto).ToList()
                };
            }

            return new LobbyResult
            {
                IsSuccess = lobbyActionOutcome.IsSuccess,
                ErrorCode = lobbyActionOutcome.ErrorCode,
                Message = lobbyActionOutcome.Message,
                Lobby = mappedLobby
            };
        }

        private static LobbyPlayer MapToPlayerDto(LobbyParticipantData participant)
        {
            return new LobbyPlayer
            {
                IdUser = participant.IdUser,
                Username = participant.Username,
                IsHost = participant.IsHost,
                IsReady = participant.IsReady
            };
        }

        public MissionPreparationConfirmation IdentifyHeartNineOwner(HeartNineIdentificationSubmission submission,
            int participantUserId)
        {
            return _specialPreparationService.IdentifyHeartNineOwner(submission, participantUserId);
        }

        public MissionPreparationConfirmation AssignMissionTrickDistribution(
            MissionTrickDistributionSubmission submission, int participantUserId)
        {
            return _specialPreparationService.AssignMissionTrickDistribution(submission, participantUserId);
        }

        public MissionPreparationConfirmation AssignMissionRole(MissionRoleAssignmentSubmission submission,
            int participantUserId)
        {
            return _specialPreparationService.AssignMissionRole(submission, participantUserId);
        }

        public MissionPreparationConfirmation RespondToBlindObjectives(BlindObjectiveResponseSubmission submission,
            int participantUserId)
        {
            return _specialPreparationService.RespondToBlindObjectives(submission, participantUserId);
        }

        public MissionObjectiveDraftDecision ProcessObjectiveDraftAction(MissionObjectiveDraftSubmission submission,
            int participantUserId)
        {
            return _objectiveDraftService.ProcessObjectiveDraftAction(submission, participantUserId);
        }

        public Contract.PlayerMatchSnapshot GetPlayerMatch(string lobbyCode, int participantUserId)
        {
            return _matchGameplayService.GetPlayerMatch(lobbyCode, participantUserId);
        }

        public MissionRetryDecision ConfirmMissionRetry(MissionRetrySubmission submission, int participantUserId)
        {
            return _missionRetryService.ConfirmMissionRetry(submission, participantUserId);
        }

        public RadioCommunicationConfirmation SubmitRadioCommunication(RadioCommunicationSubmission submission,
            int participantUserId)
        {
            return _radioCommunicationService.SubmitRadioCommunication(submission, participantUserId);
        }

        public Contract.CardPlayDecision PlayCard(Contract.CardPlaySubmission cardPlaySubmission,
            int participantUserId)
        {
            return _matchGameplayService.PlayCard(cardPlaySubmission, participantUserId);
        }

        public DistressSignalConfirmation SubmitDistressSignal(DistressSignalSubmission submission,
            int participantUserId)
        {
            return _distressSignalService.SubmitDistressSignal(submission, participantUserId);
        }

        public LeaveMatchConfirmation LeaveMatch(string lobbyCode, int participantUserId)
        {
            return _matchDepartureService.LeaveMatch(lobbyCode, participantUserId);
        }

        public DepartureResolutionConfirmation SubmitDepartureResolutionVote(
            DepartureResolutionVoteSubmission submission, int participantUserId)
        {
            return _matchDepartureService.SubmitDepartureResolutionVote(submission, participantUserId);
        }

        public void ExpireDisconnectedMatchParticipant(string lobbyCode, int participantUserId)
        {
            if (!string.IsNullOrWhiteSpace(lobbyCode) && participantUserId != 0)
            {
                LeaveLobbyAndNotify(lobbyCode, participantUserId);
            }
        }

        private void LeaveLobbyAndNotify(string lobbyCode, int participantUserId)
        {
            LobbyActionOutcome departureOutcome = _lobbyUseCase.LeaveLobby(lobbyCode, participantUserId);

            if (departureOutcome.IsSuccess)
            {
                UnregisterCallback(lobbyCode, participantUserId);
                NotifyRoomOrMatchDeparture(lobbyCode, departureOutcome, participantUserId);
            }
        }

        private static void RenewParticipantPresence(string roomKey, int participantUserId)
        {
            lock (LobbyMatchPresence.RegistryGate)
            {
                ILobbyCallback participantCallback = LobbyCallbackRegistry.Shared.GetRoomCallbacks(roomKey)
                    .FirstOrDefault(entry => entry.Key == participantUserId).Value;
                LobbyMatchPresence.Touch(roomKey, participantCallback, OperationContext.Current?.SessionId);
            }
        }

        private void EnsureMatchActionSessionBudget()
        {
            lock (_matchActionRequestGate)
            {
                MatchActionRequestBudget requestBudget = MatchActionRequestLimitPolicy.ConsumeWindow(
                    _matchActionSessionBudget, MaximumMatchActionMessagesPerSecond);
                if (requestBudget == null)
                {
                    throw new FaultException<MatchAccessFault>(new MatchAccessFault
                    {
                        FailureCode = nameof(MissionObjectiveDraftRejectionReason.RequestLimitReached)
                    });
                }

                _matchActionSessionBudget = requestBudget;
            }
        }

        private void EnsureMatchParticipantAllowed(string lobbyCode, int participantUserId)
        {
            try
            {
                EnsureParticipantOperationAllowed(participantUserId);
                EnsureRegisteredRoomChannel(lobbyCode, participantUserId);
                RenewParticipantPresence(NormalizeRoomKey(lobbyCode), participantUserId);
            }
            catch (FaultException)
            {
                _logger.Warning(MatchAccessRejectedTemplate, participantUserId, lobbyCode);
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = FaultParticipantNotAllowed
                });
            }
        }
    }
}
