using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Model.GameServices;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    public sealed class LobbyMatchClient : IMatchClient, IDisposable
    {
        private const int MaximumConcurrentMatchRequests = 1;
        private const byte LobbyStatusInGame = 2;
        private const string MatchUnavailableFaultMessage = "MatchUnavailable";
        private const string MatchCommunicationFaultTemplate =
            "WCF communication fault during match operation for lobby {LobbyCode}.";
        private const string MatchTimeoutTemplate =
            "WCF match operation timed out for lobby {LobbyCode}; aborting channel.";

        private readonly Func<LobbyServiceClient> _clientAccessor;
        private readonly Action _ensureClientIsOpen;
        private readonly ILoggerService _logger;
        private readonly SemaphoreSlim _matchRequestGate =
            new SemaphoreSlim(MaximumConcurrentMatchRequests, MaximumConcurrentMatchRequests);
        private readonly object _matchPresenceGate = new object();

        private string _registeredMatchLobbyCode;
        private Guid _observedMatchId;
        private int _observedMissionAttemptId;
        private bool _isDisposed;

        public LobbyMatchClient(Func<LobbyServiceClient> clientAccessor, Action ensureClientIsOpen,
            ILoggerService logger)
        {
            _clientAccessor = clientAccessor;
            _ensureClientIsOpen = ensureClientIsOpen;
            _logger = logger;
        }

        public event EventHandler<MatchStateChangedEventArgs> MatchStateChanged;

        public void NotifyMatchStateChanged(long matchStateVersion)
        {
            MatchStateChanged?.Invoke(this, new MatchStateChangedEventArgs(matchStateVersion));
        }

        public bool IsMatchParticipantConnected(Guid matchId, int missionAttemptId)
        {
            bool isConnected;
            lock (_matchPresenceGate)
            {
                LobbyServiceClient client = _clientAccessor();
                isConnected = !_isDisposed && client?.State == CommunicationState.Opened &&
                    _observedMatchId == matchId && _observedMissionAttemptId == missionAttemptId;
            }
            return isConnected;
        }

        public Task<MissionPreparationConfirmation> IdentifyHeartNineOwnerAsync(
            HeartNineIdentificationSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.IdentifyHeartNineOwner(submission, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<MissionPreparationConfirmation> AssignMissionTrickDistributionAsync(
            MissionTrickDistributionSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.AssignMissionTrickDistribution(submission,
                participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<MissionPreparationConfirmation> AssignMissionRoleAsync(MissionRoleAssignmentSubmission submission,
            int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.AssignMissionRole(submission, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<MissionPreparationConfirmation> RespondToBlindObjectivesAsync(
            BlindObjectiveResponseSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.RespondToBlindObjectives(submission,
                participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public async Task<PlayerMatchSnapshot> GetPlayerMatchAsync(string lobbyCode, int participantUserId)
        {
            PlayerMatchSnapshot snapshot = await ExecuteMatchOperationAsync(
                channel => channel.GetPlayerMatch(lobbyCode, participantUserId), lobbyCode, participantUserId);
            lock (_matchPresenceGate)
            {
                _observedMatchId = snapshot.MatchId;
                _observedMissionAttemptId = snapshot.MissionPreparation.MissionAttemptId;
            }
            return snapshot;
        }

        public Task<RadioCommunicationConfirmation> SubmitRadioCommunicationAsync(
            RadioCommunicationSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.SubmitRadioCommunication(submission,
                participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<CardPlayDecision> PlayCardAsync(CardPlaySubmission cardPlaySubmission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.PlayCard(cardPlaySubmission, participantUserId),
                cardPlaySubmission.LobbyCode, participantUserId);
        }

        public Task<MissionObjectiveDraftDecision> ProcessObjectiveDraftActionAsync(
            MissionObjectiveDraftSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.ProcessObjectiveDraftAction(submission,
                participantUserId), submission.LobbyCode, participantUserId);
        }

        public Task<MissionRetryDecision> ConfirmMissionRetryAsync(MissionRetrySubmission submission,
            int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.ConfirmMissionRetry(submission, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<DistressSignalConfirmation> SubmitDistressSignalAsync(
            DistressSignalSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(
                channel => channel.SubmitDistressSignal(submission, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public async Task<LeaveMatchConfirmation> LeaveMatchAsync(string lobbyCode, int participantUserId)
        {
            LeaveMatchConfirmation leaveMatchConfirmation = await ExecuteMatchOperationAsync(
                channel => channel.LeaveMatch(lobbyCode, participantUserId), lobbyCode, participantUserId);

            ResetObservedMatch();
            return leaveMatchConfirmation;
        }

        public void ResetObservedMatch()
        {
            lock (_matchPresenceGate)
            {
                _registeredMatchLobbyCode = null;
                _observedMatchId = Guid.Empty;
                _observedMissionAttemptId = 0;
            }
        }

        private void AbortChannelSafely()
        {
            try
            {
                _clientAccessor()?.Abort();
            }
            catch (CommunicationException)
            {
                // Ignore errors while aborting an already faulted channel.
            }
            catch (TimeoutException)
            {
                // Ignore timeouts while aborting an already faulted channel.
            }
        }

        public Task<DepartureResolutionConfirmation> SubmitDepartureResolutionVoteAsync(
            DepartureResolutionVoteSubmission submission, int participantUserId)
        {
            return ExecuteMatchOperationAsync(channel => channel.SubmitDepartureResolutionVote(submission,
                participantUserId), submission.LobbyCode, participantUserId);
        }

        private async Task<T> ExecuteMatchOperationAsync<T>(Func<LobbyServiceClient, T> matchOperation,
            string lobbyCode, int participantUserId)
        {
            T matchOperationResult;
            await _matchRequestGate.WaitAsync();
            try
            {
                matchOperationResult = await Task.Run(() => InvokeMatchOperation(matchOperation, lobbyCode,
                    participantUserId));
            }
            catch (FaultException<MatchAccessFault> ex)
            {
                throw CreateAccessDeniedException(ex);
            }
            catch (FaultException<RadioCommunicationFault> ex)
            {
                throw CreateRadioFailureException(ex);
            }
            catch (FaultException<MissionPreparationFault> ex)
            {
                throw CreatePreparationFailureException(ex);
            }
            catch (FaultException<DistressSignalFault> ex)
            {
                throw CreateDistressFailureException(ex);
            }
            catch (FaultException<DepartureResolutionFault> ex)
            {
                throw CreateDepartureFailureException(ex);
            }
            catch (FaultException ex)
            {
                throw new MatchClientException(new MatchClientFailureDetail
                {
                    FailureKind = MatchClientFailureKind.MatchUnavailable,
                    Message = ex.Message
                }, ex);
            }
            catch (CommunicationException ex)
            {
                _logger.Error(ex, MatchCommunicationFaultTemplate, lobbyCode);
                _registeredMatchLobbyCode = null;
                AbortChannelSafely();
                throw new MatchClientException(new MatchClientFailureDetail
                {
                    FailureKind = MatchClientFailureKind.CommunicationLost,
                    Message = ex.Message
                }, ex);
            }
            catch (TimeoutException ex)
            {
                _logger.Error(ex, MatchTimeoutTemplate, lobbyCode);
                _registeredMatchLobbyCode = null;
                AbortChannelSafely();
                throw new MatchClientException(new MatchClientFailureDetail
                {
                    FailureKind = MatchClientFailureKind.Timeout,
                    Message = ex.Message
                }, ex);
            }
            finally
            {
                _matchRequestGate.Release();
            }
            return matchOperationResult;
        }

        private T InvokeMatchOperation<T>(Func<LobbyServiceClient, T> matchOperation, string lobbyCode,
            int participantUserId)
        {
            EnsureMatchParticipantChannel(lobbyCode, participantUserId);
            return matchOperation(_clientAccessor());
        }

        private void EnsureMatchParticipantChannel(string lobbyCode, int participantUserId)
        {
            LobbyServiceClient client = _clientAccessor();
            bool isChannelReplaced = client == null || client.State == CommunicationState.Faulted ||
                client.State == CommunicationState.Closed;
            _ensureClientIsOpen();
            client = _clientAccessor();
            if (isChannelReplaced || _registeredMatchLobbyCode != lobbyCode)
            {
                LobbyResult entryDecision = client.JoinLobbyByCode(lobbyCode, participantUserId);
                PreserveGuestCredential(entryDecision);
                if (!entryDecision.IsSuccess)
                {
                    throw CreateMatchUnavailableException();
                }

                if (entryDecision.Lobby == null || entryDecision.Lobby.Status != LobbyStatusInGame)
                {
                    LeaveUnexpectedLobbySafely(client, lobbyCode, participantUserId);
                    throw CreateMatchUnavailableException();
                }

                _registeredMatchLobbyCode = lobbyCode;
            }
        }

        private static MatchClientException CreateMatchUnavailableException()
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.MatchUnavailable,
                Message = MatchUnavailableFaultMessage
            });
        }

        private static MatchClientException CreateAccessDeniedException(FaultException<MatchAccessFault> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.AccessDenied,
                Message = ex.Message,
                FailureCode = ex.Detail?.FailureCode,
                AccessFault = ex.Detail
            }, ex);
        }

        private static MatchClientException CreateRadioFailureException(FaultException<RadioCommunicationFault> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.RadioCommunicationRejected,
                Message = ex.Message,
                RadioFailureReason = ex.Detail?.FailureReason
            }, ex);
        }

        private static MatchClientException CreatePreparationFailureException(
            FaultException<MissionPreparationFault> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.MissionPreparationRejected,
                Message = ex.Message,
                PreparationFailureReason = ex.Detail?.FailureReason
            }, ex);
        }

        private static MatchClientException CreateDistressFailureException(FaultException<DistressSignalFault> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.DistressSignalRejected,
                Message = ex.Message,
                DistressFailureReason = ex.Detail?.FailureReason
            }, ex);
        }

        private static MatchClientException CreateDepartureFailureException(
            FaultException<DepartureResolutionFault> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.DepartureResolutionRejected,
                Message = ex.Message,
                DepartureFailureReason = ex.Detail?.FailureReason
            }, ex);
        }

        private static void LeaveUnexpectedLobbySafely(LobbyServiceClient client, string lobbyCode,
            int participantUserId)
        {
            try
            {
                client?.LeaveLobby(lobbyCode, participantUserId);
            }
            catch (CommunicationException)
            {
                // Ignore cleanup errors when abandoning a lobby that already returned to waiting state.
            }
            catch (TimeoutException)
            {
                // Ignore cleanup timeouts when abandoning a lobby that already returned to waiting state.
            }
        }

        private static void PreserveGuestCredential(LobbyResult entryDecision)
        {
            if (entryDecision != null && !string.IsNullOrEmpty(entryDecision.GuestSessionToken) &&
                UserSession.Current.CurrentUser != null)
            {
                UserSession.Current.CurrentUser.GuestSessionToken = entryDecision.GuestSessionToken;
            }
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _matchRequestGate.Dispose();
            }
        }
    }
}
