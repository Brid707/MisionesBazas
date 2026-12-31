using System.Collections.Generic;
using System.Linq;
using LobbyContract = Model.GameServices.Lobby;
using LobbyFailureReasonContract = Model.GameServices.LobbyFailureReason;
using LobbyPlayerContract = Model.GameServices.LobbyPlayer;
using LobbyResultContract = Model.GameServices.LobbyResult;
using LobbySettingsContract = Model.GameServices.LobbySettings;

namespace Model.Services
{
    /// <summary>Translates the lobby room contracts to client models and back.</summary>
    internal static class LobbyContractMapper
    {
        private static readonly IReadOnlyDictionary<LobbyFailureReasonContract, LobbyFailureReason>
            FailureReasonsByContract = new Dictionary<LobbyFailureReasonContract, LobbyFailureReason>
            {
                { LobbyFailureReasonContract.None, LobbyFailureReason.None },
                { LobbyFailureReasonContract.ValidationFailed, LobbyFailureReason.ValidationFailed },
                { LobbyFailureReasonContract.UserNotFound, LobbyFailureReason.UserNotFound },
                { LobbyFailureReasonContract.LobbyNotFound, LobbyFailureReason.LobbyNotFound },
                { LobbyFailureReasonContract.LobbyFull, LobbyFailureReason.LobbyFull },
                { LobbyFailureReasonContract.LobbyInProgress, LobbyFailureReason.LobbyInProgress },
                { LobbyFailureReasonContract.HostRequired, LobbyFailureReason.HostRequired },
                {
                    LobbyFailureReasonContract.KickedParticipantReentryDenied,
                    LobbyFailureReason.KickedParticipantReentryDenied
                },
                { LobbyFailureReasonContract.PersistenceFailure, LobbyFailureReason.PersistenceFailure }
            };

        public static Lobby MapLobby(LobbyContract lobby)
        {
            Lobby mappedLobby = null;
            if (lobby != null)
            {
                mappedLobby = new Lobby
                {
                    LobbyCode = lobby.LobbyCode,
                    HostUserId = lobby.HostUserId,
                    IsPrivate = lobby.IsPrivate,
                    IsChatSendingAvailable = lobby.IsChatSendingAvailable,
                    PlayerLimit = lobby.PlayerLimit,
                    TargetMissionCount = lobby.TargetMissionCount,
                    Status = lobby.Status,
                    StateVersion = lobby.StateVersion,
                    Players = MapLobbyPlayers(lobby.Players)
                };
            }
            return mappedLobby;
        }

        public static LobbyPlayer MapLobbyPlayer(LobbyPlayerContract player)
        {
            LobbyPlayer mappedPlayer = null;
            if (player != null)
            {
                mappedPlayer = new LobbyPlayer
                {
                    IdUser = player.IdUser,
                    Username = player.Username,
                    IsHost = player.IsHost,
                    IsReady = player.IsReady
                };
            }
            return mappedPlayer;
        }

        public static LobbyResult MapLobbyResult(LobbyResultContract result)
        {
            LobbyResult mappedResult = null;
            if (result != null)
            {
                mappedResult = new LobbyResult
                {
                    IsSuccess = result.IsSuccess,
                    FailureReason = MapFailureReason(result.FailureReason),
                    Lobby = MapLobby(result.Lobby),
                    GuestUserId = result.GuestUserId,
                    GuestSessionToken = result.GuestSessionToken
                };
            }
            return mappedResult;
        }

        public static LobbySettingsContract MapToContract(LobbySettings lobbySettings)
        {
            return new LobbySettingsContract
            {
                TargetMissionCount = lobbySettings.TargetMissionCount,
                PlayerLimit = lobbySettings.PlayerLimit,
                IsPrivate = lobbySettings.IsPrivate
            };
        }

        private static LobbyPlayer[] MapLobbyPlayers(IEnumerable<LobbyPlayerContract> players)
        {
            return players?.Where(player => player != null).Select(MapLobbyPlayer).ToArray();
        }

        private static LobbyFailureReason MapFailureReason(LobbyFailureReasonContract failureReason)
        {
            return FailureReasonsByContract.TryGetValue(failureReason, out LobbyFailureReason mappedReason)
                ? mappedReason
                : LobbyFailureReason.PersistenceFailure;
        }
    }
}
