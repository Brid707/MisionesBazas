using System;
using System.Collections.Concurrent;
using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application
{
    /// <summary>
    /// Orchestrates in-memory authoritative lobby room operations, implementing the <see cref="ILobbyUseCase"/> port.
    /// </summary>
    public sealed class LobbyUseCase : ILobbyUseCase, IAccountParticipationGuard
    {
        private const string LobbyCreatedSuccessfullyTemplate =
            "Lobby {LobbyCode} created by host user {HostUserId}.";
        private const string LobbyTransitionedToGameTemplate =
            "Lobby {LobbyCode} transitioned to match with {PlayerCount} players.";
        private const string LobbyDisbandedTemplate =
            "Lobby {LobbyCode} closed and disbanded.";
        private const string CreateLobbyHostNotFoundTemplate =
            "Host user {HostUserId} not found when creating lobby.";
        private const string CreateLobbyPersistenceFailureTemplate =
            "Aborted lobby creation for host user {HostUserId} due to database failure.";
        private const string JoinLobbyPersistenceFailureTemplate =
            "Aborted join to lobby {LobbyCode} for user {UserId} due to database failure.";
        private const string ParticipantKickedFromLobbyTemplate =
            "Player {TargetUserId} was kicked from lobby {LobbyCode} by host {HostUserId}.";

        private readonly IAccountOperationLock _accountOperations;
        private readonly IUserRepository _userRepository;
        private readonly ILobbyHostSelection _lobbyHostSelection;
        private readonly ILobbyCodeGenerator _lobbyCodeGenerator;
        private readonly IIdentifierGenerator _identifierGenerator;
        private readonly ILoggerService _logger;
        private readonly ConcurrentDictionary<string, LobbyRoomData> _activeLobbies;

        public LobbyUseCase(LobbyUseCaseDependencyContext dependencies, ILoggerService logger = null)
        {
            _accountOperations = dependencies.AccountOperations;
            Match = dependencies.MatchUseCase;
            _userRepository = dependencies.UserRepository;
            _lobbyHostSelection = dependencies.LobbyHostSelection;
            _lobbyCodeGenerator = dependencies.LobbyCodeGenerator;
            _identifierGenerator = dependencies.IdentifierGenerator;
            _logger = logger;
            _activeLobbies = new ConcurrentDictionary<string, LobbyRoomData>(StringComparer.OrdinalIgnoreCase);
        }

        public IMatchUseCase Match { get; }

        public bool HasActiveParticipation(int accountUserId)
        {
            bool hasParticipation = false;
            foreach (LobbyRoomData lobby in _activeLobbies.Values)
            {
                lock (lobby)
                {
                    hasParticipation |= lobby.Players.Any(player => player.IdUser == accountUserId);
                }
            }

            return hasParticipation;
        }

        public LobbyActionOutcome CreateLobby(int hostUserId, LobbyConfiguration lobbyConfiguration)
        {
            return ExecuteUnderAccountLockOrFail(hostUserId,
                () => CreateLobbyUnderAccountLock(hostUserId, lobbyConfiguration));
        }

        private LobbyActionOutcome ExecuteUnderAccountLockOrFail(int userId, Func<LobbyActionOutcome> operation)
        {
            LobbyActionOutcome outcome;
            if (_accountOperations == null)
            {
                outcome = CreateErrorOutcome(LobbyFailureReason.PersistenceFailure);
            }
            else
            {
                outcome = _accountOperations.ExecuteUnderAccountLock(userId, operation);
            }

            return outcome;
        }

        private LobbyActionOutcome CreateLobbyUnderAccountLock(int hostUserId, LobbyConfiguration lobbyConfiguration)
        {
            LobbyActionOutcome outcome;
            UserAccountLookupResult hostLookup = FindUserById(hostUserId);

            if (hostLookup.HasDatabaseError)
            {
                _logger.Error(hostLookup.FailureException, CreateLobbyPersistenceFailureTemplate, hostUserId);
                outcome = CreateErrorOutcome(LobbyFailureReason.PersistenceFailure);
            }
            else if (hostLookup.Account == null)
            {
                _logger.Warning(CreateLobbyHostNotFoundTemplate, hostUserId);
                outcome = CreateErrorOutcome(LobbyFailureReason.UserNotFound);
            }
            else
            {
                outcome = InitializeNewLobby(hostLookup.Account, lobbyConfiguration);
            }

            return outcome;
        }

        public LobbyActionOutcome JoinLobby(string lobbyCode, int userId)
        {
            return ExecuteUnderAccountLockOrFail(userId, () => JoinLobbyUnderAccountLock(lobbyCode, userId));
        }

        private LobbyActionOutcome JoinLobbyUnderAccountLock(string lobbyCode, int userId)
        {
            LobbyActionOutcome outcome;
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (!LobbyCodeRules.IsCodeFormatValid(normalizedCode))
            {
                outcome = CreateErrorOutcome(LobbyFailureReason.ValidationFailed);
            }
            else if (!_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                outcome = CreateErrorOutcome(LobbyFailureReason.LobbyNotFound);
            }
            else
            {
                outcome = TryAddParticipantToLobby(lobby, userId);
            }

            return outcome;
        }

        public LobbyActionOutcome LeaveLobby(string lobbyCode, int userId)
        {
            LobbyActionOutcome outcome = CreateErrorOutcome(LobbyFailureReason.LobbyNotFound);
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                outcome = RemoveParticipantFromRoom(lobby, userId);
                if (outcome.IsRoomDisbanded || (outcome.Lobby != null && outcome.Lobby.Players.Count == 0))
                {
                    _activeLobbies.TryRemove(normalizedCode, out LobbyRoomData _);
                    _logger.Information(LobbyDisbandedTemplate, normalizedCode);
                }
            }

            return outcome;
        }

        public LobbyActionOutcome KickPlayer(string lobbyCode, int hostUserId, int targetUserId)
        {
            LobbyActionOutcome outcome = CreateErrorOutcome(LobbyFailureReason.ValidationFailed);
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (hostUserId != targetUserId && _activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                outcome = TryKickParticipantUnderLock(lobby, hostUserId, targetUserId);
            }

            return outcome;
        }

        /// <inheritdoc />
        public LobbyActionOutcome AuthorizeKickedPlayerReentry(string lobbyCode, int hostUserId, int targetUserId)
        {
            LobbyActionOutcome reentryAuthorization = CreateErrorOutcome(LobbyFailureReason.LobbyNotFound);
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);
            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                reentryAuthorization = AuthorizeReentryUnderLock(lobby, hostUserId, targetUserId);
            }

            return reentryAuthorization;
        }

        public LobbyActionOutcome UpdatePlayerReadiness(string lobbyCode, int userId, bool isReady)
        {
            LobbyActionOutcome outcome = CreateErrorOutcome(LobbyFailureReason.LobbyNotFound);
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                outcome = TryUpdateReadinessUnderLock(lobby, userId, isReady);
            }

            return outcome;
        }

        public string GetParticipantUsername(string lobbyCode, int userId)
        {
            string username = null;
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                lock (lobby)
                {
                    LobbyParticipantData participant = FindParticipantById(lobby, userId);
                    if (participant != null)
                    {
                        username = participant.Username;
                    }
                }
            }

            return username;
        }

        public bool CanTransitionLobbyToGame(string lobbyCode, int hostUserId)
        {
            bool canStart = false;
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                canStart = CanTransitionLobbyToGameUnderLock(lobby, hostUserId);
            }

            return canStart;
        }

        public LobbyMatchStartOutcome StartMatchFromLobby(string lobbyCode, int hostUserId)
        {
            LobbyMatchStartOutcome startOutcome = LobbyMatchStartOutcome.CreateNotStarted();
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);
            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby) &&
                CanTransitionLobbyToGameUnderLock(lobby, hostUserId))
            {
                int gameId = Math.Max(1, normalizedCode.GetHashCode() & int.MaxValue);
                startOutcome = LobbyMatchStartOutcome.CreateStarted(gameId);
            }

            return startOutcome;
        }

        private bool CanTransitionLobbyToGameUnderLock(LobbyRoomData lobby, int hostUserId)
        {
            bool canStart = false;

            lock (lobby)
            {
                bool isRequestedByHost = lobby.HostUserId == hostUserId;
                if (isRequestedByHost && lobby.Status == LobbyRoomRules.StatusInGame)
                {
                    canStart = true;
                }
                bool isEveryPlayerReady = lobby.Players.All(player => player.IsReady || player.IsHost);

                if (isRequestedByHost &&
                    LobbyRoomRules.CanLaunchMatch(lobby.Players.Count, isEveryPlayerReady, lobby.Status))
                {
                    LaunchLobbyMatch(lobby);
                    canStart = true;
                }
            }

            return canStart;
        }

        private void LaunchLobbyMatch(LobbyRoomData lobby)
        {
            Match.StartMatch(new MatchStartContext
            {
                LobbyCode = lobby.LobbyCode,
                LobbyInstanceId = lobby.LobbyInstanceId,
                ParticipantUserIds = lobby.Players.Select(player => player.IdUser).ToArray(),
                TargetMissionCount = lobby.TargetMissionCount
            });
            lobby.MarkMatchStarted();
            _logger.Information(LobbyTransitionedToGameTemplate, lobby.LobbyCode, lobby.Players.Count);
        }

        public LobbyActionOutcome ReturnLobbyToWaitingState(string lobbyCode)
        {
            LobbyActionOutcome lobbyActionOutcome = CreateErrorOutcome(LobbyFailureReason.LobbyNotFound);
            string normalizedCode = LobbyCodeRules.NormalizeCode(lobbyCode);

            if (_activeLobbies.TryGetValue(normalizedCode, out LobbyRoomData lobby))
            {
                lobbyActionOutcome = ApplyReturnToWaitingUnderLock(lobby);

                if (lobbyActionOutcome.IsRoomDisbanded)
                {
                    _activeLobbies.TryRemove(normalizedCode, out LobbyRoomData _);
                    _logger.Information(LobbyDisbandedTemplate, normalizedCode);
                }
            }

            return lobbyActionOutcome;
        }

        private static LobbyActionOutcome ApplyReturnToWaitingUnderLock(LobbyRoomData lobby)
        {
            LobbyActionOutcome lobbyActionOutcome;

            lock (lobby)
            {
                if (lobby.Players.Count == 0)
                {
                    lobby.CloseDisbandedRoom();
                    lobbyActionOutcome = LobbyActionOutcome.CreateDisbanded(lobby.CreateSnapshot());
                }
                else
                {
                    lobby.ReturnToWaiting();
                    lobbyActionOutcome = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot());
                }
            }

            return lobbyActionOutcome;
        }

        public LobbyActionOutcome UpdateLobbySettings(string lobbyCode, int requesterUserId,
            LobbyConfiguration lobbyConfiguration)
        {
            LobbyActionOutcome configurationUpdate = CreateErrorOutcome(LobbyFailureReason.LobbyNotFound);
            if (_activeLobbies.TryGetValue(LobbyCodeRules.NormalizeCode(lobbyCode), out LobbyRoomData lobby))
            {
                lock (lobby)
                {
                    configurationUpdate = ApplyLobbyConfiguration(lobby, requesterUserId, lobbyConfiguration);
                }
            }

            return configurationUpdate;
        }

        public LobbyActionOutcome DisconnectLobbyParticipant(string lobbyCode, int participantUserId)
        {
            LobbyActionOutcome participantDeparture = CreateErrorOutcome(LobbyFailureReason.LobbyInProgress);
            if (_activeLobbies.TryGetValue(LobbyCodeRules.NormalizeCode(lobbyCode), out LobbyRoomData lobby))
            {
                participantDeparture = RemoveDisconnectedWaitingParticipant(lobby, participantUserId);
            }

            return participantDeparture;
        }

        private LobbyActionOutcome RemoveDisconnectedWaitingParticipant(LobbyRoomData lobby, int participantUserId)
        {
            LobbyActionOutcome participantDeparture = CreateErrorOutcome(LobbyFailureReason.LobbyInProgress);
            lock (lobby)
            {
                if (LobbyRoomRules.IsRoomWaitingForPlayers(lobby.Status))
                {
                    participantDeparture = LeaveLobby(lobby.LobbyCode, participantUserId);
                }
            }

            return participantDeparture;
        }

        private static LobbyActionOutcome ApplyLobbyConfiguration(LobbyRoomData lobby, int requesterUserId,
            LobbyConfiguration lobbyConfiguration)
        {
            LobbyActionOutcome configurationUpdate = ValidateLobbyConfigurationFailure(lobby, requesterUserId,
                lobbyConfiguration);
            if (configurationUpdate == null)
            {
                lobby.ApplyConfiguration(lobbyConfiguration);
                configurationUpdate = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot());
            }

            return configurationUpdate;
        }

        private static LobbyActionOutcome ValidateLobbyConfigurationFailure(LobbyRoomData lobby, int requesterUserId,
            LobbyConfiguration lobbyConfiguration)
        {
            LobbyActionOutcome configurationFailure = ValidateHostWaitingRoomActionFailure(lobby, requesterUserId);
            if (configurationFailure == null && (lobbyConfiguration == null ||
                !LobbyRoomRules.IsConfigurationValid(lobbyConfiguration.TargetMissionCount,
                    lobbyConfiguration.PlayerLimit, lobby.Players.Count)))
            {
                configurationFailure = CreateErrorOutcome(LobbyFailureReason.ValidationFailed);
            }

            return configurationFailure;
        }

        private static LobbyActionOutcome ValidateHostWaitingRoomActionFailure(LobbyRoomData lobby, int requesterUserId)
        {
            LobbyActionOutcome actionFailure = null;
            if (lobby.HostUserId != requesterUserId)
            {
                actionFailure = CreateErrorOutcome(LobbyFailureReason.HostRequired);
            }
            else if (!LobbyRoomRules.IsRoomWaitingForPlayers(lobby.Status))
            {
                actionFailure = CreateErrorOutcome(LobbyFailureReason.LobbyInProgress);
            }

            return actionFailure;
        }

        private LobbyActionOutcome InitializeNewLobby(UserAccount hostAccount, LobbyConfiguration lobbyConfiguration)
        {
            byte sanitizedMissions = LobbyRoomRules.ResolveTargetMissionCount(lobbyConfiguration.TargetMissionCount);
            byte sanitizedLimit = LobbyRoomRules.ResolvePlayerLimit(lobbyConfiguration.PlayerLimit);
            string generatedCode = GenerateUniqueLobbyCode();

            LobbyParticipantData hostParticipant = new LobbyParticipantData
            {
                IdUser = hostAccount.IdUser,
                Username = hostAccount.Username,
                IsHost = true,
                IsReady = true
            };

            var sanitizedConfiguration = new LobbyConfiguration
            {
                TargetMissionCount = sanitizedMissions,
                PlayerLimit = sanitizedLimit,
                IsPrivate = lobbyConfiguration.IsPrivate
            };
            var newLobby = new LobbyRoomData(generatedCode, hostParticipant, sanitizedConfiguration)
            {
                LobbyInstanceId = _identifierGenerator.GenerateGuid()
            };
            LobbyRoomData roomSnapshot = newLobby.CreateSnapshot();
            LobbyParticipantData hostSnapshot = CloneParticipant(hostParticipant);

            _activeLobbies[generatedCode] = newLobby;
            _logger.Information(LobbyCreatedSuccessfullyTemplate, generatedCode, hostAccount.IdUser);

            return LobbyActionOutcome.CreateSucceeded(roomSnapshot, hostSnapshot);
        }

        private static LobbyActionOutcome AuthorizeReentryUnderLock(LobbyRoomData lobby, int requesterUserId,
            int targetUserId)
        {
            LobbyActionOutcome reentryAuthorization;
            lock (lobby)
            {
                reentryAuthorization = ValidateReentryAuthorizationFailure(lobby, requesterUserId, targetUserId);
                if (reentryAuthorization == null)
                {
                    lobby.AuthorizeKickedParticipantReentry(targetUserId);
                    reentryAuthorization = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot());
                }
            }

            return reentryAuthorization;
        }

        private static LobbyActionOutcome ValidateReentryAuthorizationFailure(LobbyRoomData lobby, int requesterUserId,
            int targetUserId)
        {
            LobbyActionOutcome reentryFailure = null;
            if (!LobbyRoomRules.IsRoomWaitingForPlayers(lobby.Status))
            {
                reentryFailure = CreateErrorOutcome(LobbyFailureReason.LobbyInProgress);
            }
            else if (FindParticipantById(lobby, requesterUserId) == null)
            {
                reentryFailure = CreateErrorOutcome(LobbyFailureReason.UserNotFound);
            }
            else if (targetUserId == requesterUserId || targetUserId == 0)
            {
                reentryFailure = CreateErrorOutcome(LobbyFailureReason.ValidationFailed);
            }

            return reentryFailure;
        }

        private LobbyActionOutcome TryAddParticipantToLobby(LobbyRoomData lobby, int userId)
        {
            LobbyActionOutcome outcome;
            UserAccountLookupResult userLookup = FindUserById(userId);

            if (userLookup.HasDatabaseError)
            {
                _logger.Error(userLookup.FailureException, JoinLobbyPersistenceFailureTemplate, lobby.LobbyCode,
                    userId);
                outcome = CreateErrorOutcome(LobbyFailureReason.PersistenceFailure);
            }
            else if (userLookup.Account == null)
            {
                outcome = CreateErrorOutcome(LobbyFailureReason.UserNotFound);
            }
            else
            {
                lock (lobby)
                {
                    outcome = AddOrRefreshParticipantUnderLock(lobby, userLookup.Account);
                }
            }

            return outcome;
        }

        private static LobbyActionOutcome AddOrRefreshParticipantUnderLock(LobbyRoomData lobby, UserAccount userAccount)
        {
            LobbyActionOutcome lobbyEntryDecision;
            if (lobby.IsParticipantKicked(userAccount.IdUser))
            {
                lobbyEntryDecision = CreateErrorOutcome(LobbyFailureReason.KickedParticipantReentryDenied);
            }
            else
            {
                lobbyEntryDecision = AddUnrestrictedParticipantUnderLock(lobby, userAccount);
            }

            return lobbyEntryDecision;
        }

        private static LobbyActionOutcome AddUnrestrictedParticipantUnderLock(LobbyRoomData lobby,
            UserAccount userAccount)
        {
            LobbyActionOutcome outcome;
            LobbyParticipantData existing = FindParticipantById(lobby, userAccount.IdUser);

            if (existing != null)
            {
                outcome = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot(), CloneParticipant(existing));
            }
            else if (!LobbyRoomRules.IsRoomWaitingForPlayers(lobby.Status))
            {
                outcome = CreateErrorOutcome(LobbyFailureReason.LobbyInProgress);
            }
            else if (!LobbyRoomRules.HasAvailableSlot(lobby.Players.Count, lobby.PlayerLimit))
            {
                outcome = CreateErrorOutcome(LobbyFailureReason.LobbyFull);
            }
            else
            {
                LobbyParticipantData newParticipant = new LobbyParticipantData
                {
                    IdUser = userAccount.IdUser,
                    Username = userAccount.Username,
                    IsHost = false,
                    IsReady = false
                };

                lobby.AddParticipant(newParticipant);
                outcome = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot(), CloneParticipant(newParticipant));
            }

            return outcome;
        }

        private LobbyActionOutcome RemoveParticipantFromRoom(LobbyRoomData lobby, int userId)
        {
            LobbyActionOutcome outcome = CreateErrorOutcome(LobbyFailureReason.UserNotFound);

            lock (lobby)
            {
                LobbyParticipantData existing = FindParticipantById(lobby, userId);
                if (existing != null)
                {
                    LobbyParticipantData departedSnapshot = CloneParticipant(existing);
                    lobby.RemoveParticipant(existing, _lobbyHostSelection);
                    bool isDisbanded = lobby.Players.Count == 0;
                    LobbyRoomData roomSnapshot = lobby.CreateSnapshot();
                    outcome = isDisbanded
                        ? LobbyActionOutcome.CreateDisbanded(roomSnapshot, departedSnapshot)
                        : LobbyActionOutcome.CreateSucceeded(roomSnapshot, departedSnapshot);
                }
            }

            return outcome;
        }

        private LobbyActionOutcome TryKickParticipantUnderLock(LobbyRoomData lobby, int hostUserId, int targetUserId)
        {
            LobbyActionOutcome outcome = CreateErrorOutcome(LobbyFailureReason.ValidationFailed);

            lock (lobby)
            {
                LobbyParticipantData target = FindParticipantById(lobby, targetUserId);
                if (lobby.HostUserId == hostUserId && target != null && lobby.Status == LobbyRoomRules.StatusWaiting)
                {
                    LobbyParticipantData targetSnapshot = CloneParticipant(target);
                    lobby.KickParticipant(target);
                    _logger.Warning(ParticipantKickedFromLobbyTemplate, targetUserId, lobby.LobbyCode, hostUserId);
                    outcome = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot(), targetSnapshot);
                }
            }

            return outcome;
        }

        private static LobbyActionOutcome TryUpdateReadinessUnderLock(LobbyRoomData lobby, int userId, bool isReady)
        {
            LobbyActionOutcome outcome = CreateErrorOutcome(LobbyFailureReason.UserNotFound);

            lock (lobby)
            {
                LobbyParticipantData participant = FindParticipantById(lobby, userId);
                if (participant != null)
                {
                    lobby.UpdateParticipantReadiness(participant, isReady);
                    outcome = LobbyActionOutcome.CreateSucceeded(lobby.CreateSnapshot(), CloneParticipant(participant));
                }
            }

            return outcome;
        }

        private static LobbyParticipantData FindParticipantById(LobbyRoomData lobby, int userId)
        {
            return lobby.Players.FirstOrDefault(player => player.IdUser == userId);
        }

        private UserAccountLookupResult FindUserById(int userId)
        {
            UserAccountLookupResult lookupResult = UserAccountLookupResult.CreateCompleted(null);

            if (userId > 0)
            {
                try
                {
                    lookupResult = UserAccountLookupResult.CreateCompleted(_userRepository.GetUserById(userId));
                }
                catch (InvalidOperationException ex)
                {
                    lookupResult = UserAccountLookupResult.CreateFailed(ex);
                }
            }
            else if (GuestIdentityRules.IsGuestUserId(userId))
            {
                lookupResult = UserAccountLookupResult.CreateCompleted(new UserAccount
                {
                    IdUser = userId,
                    Username = GuestIdentityRules.BuildGuestUsername(userId),
                    Email = string.Empty
                });
            }

            return lookupResult;
        }

        private string GenerateUniqueLobbyCode()
        {
            string candidateCode;
            do
            {
                candidateCode = _lobbyCodeGenerator.GenerateCode();
            }
            while (_activeLobbies.ContainsKey(candidateCode));

            return candidateCode;
        }

        private static LobbyParticipantData CloneParticipant(LobbyParticipantData source)
        {
            return new LobbyParticipantData
            {
                IdUser = source.IdUser,
                Username = source.Username,
                IsHost = source.IsHost,
                IsReady = source.IsReady
            };
        }

        private static LobbyActionOutcome CreateErrorOutcome(LobbyFailureReason failureReason)
        {
            return LobbyActionOutcome.CreateFailed(failureReason);
        }
    }
}
