using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using BlindObjectiveResponseSubmissionContract = Model.GameServices.BlindObjectiveResponseSubmission;
using CardPlayDecisionContract = Model.GameServices.CardPlayDecision;
using CardPlaySubmissionContract = Model.GameServices.CardPlaySubmission;
using DepartureResolutionConfirmationContract = Model.GameServices.DepartureResolutionConfirmation;
using DepartureResolutionFaultContract = Model.GameServices.DepartureResolutionFault;
using DepartureResolutionVoteSubmissionContract = Model.GameServices.DepartureResolutionVoteSubmission;
using DistressSignalConfirmationContract = Model.GameServices.DistressSignalConfirmation;
using DistressSignalFaultContract = Model.GameServices.DistressSignalFault;
using DistressSignalSubmissionContract = Model.GameServices.DistressSignalSubmission;
using HeartNineIdentificationSubmissionContract = Model.GameServices.HeartNineIdentificationSubmission;
using LeaveMatchConfirmationContract = Model.GameServices.LeaveMatchConfirmation;
using LobbyResultContract = Model.GameServices.LobbyResult;
using MatchAccessFaultContract = Model.GameServices.MatchAccessFault;
using MissionObjectiveDraftDecisionContract = Model.GameServices.MissionObjectiveDraftDecision;
using MissionObjectiveDraftSubmissionContract = Model.GameServices.MissionObjectiveDraftSubmission;
using MissionPreparationConfirmationContract = Model.GameServices.MissionPreparationConfirmation;
using MissionPreparationFaultContract = Model.GameServices.MissionPreparationFault;
using MissionRetryDecisionContract = Model.GameServices.MissionRetryDecision;
using MissionRetrySubmissionContract = Model.GameServices.MissionRetrySubmission;
using MissionRoleAssignmentSubmissionContract = Model.GameServices.MissionRoleAssignmentSubmission;
using MissionTrickDistributionSubmissionContract = Model.GameServices.MissionTrickDistributionSubmission;
using PlayerMatchSnapshotContract = Model.GameServices.PlayerMatchSnapshot;
using RadioCommunicationConfirmationContract = Model.GameServices.RadioCommunicationConfirmation;
using RadioCommunicationFaultContract = Model.GameServices.RadioCommunicationFault;
using RadioCommunicationSubmissionContract = Model.GameServices.RadioCommunicationSubmission;

namespace Model.Services
{
    /// <summary>
    /// Sends match requests one at a time over the lobby channel and restores the participant after a reconnection.
    /// </summary>
    public sealed class LobbyMatchClient : ILobbyMatchClient
    {
        private const int MaximumConcurrentMatchRequests = 1;
        private const byte LobbyStatusInGame = 2;
        private const string MatchUnavailableFaultMessage = "MatchUnavailable";
        private const string MatchCommunicationFaultTemplate =
            "WCF communication fault during match operation for lobby {LobbyCode}.";
        private const string MatchTimeoutTemplate =
            "WCF match operation timed out for lobby {LobbyCode}; aborting channel.";

        private readonly Func<ILobbyServiceClient> _clientAccessor;
        private readonly Action _ensureClientIsOpen;
        private readonly ILoggerService _logger;
        private readonly SemaphoreSlim _matchRequestGate =
            new SemaphoreSlim(MaximumConcurrentMatchRequests, MaximumConcurrentMatchRequests);
        private readonly object _matchPresenceGate = new object();

        private string _registeredMatchLobbyCode;
        private Guid _observedMatchId;
        private int _observedMissionAttemptId;
        private volatile bool _isDisposed;

        public LobbyMatchClient(Func<ILobbyServiceClient> clientAccessor, Action ensureClientIsOpen,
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
                ILobbyServiceClient client = _clientAccessor();
                isConnected = !_isDisposed && client?.State == CommunicationState.Opened &&
                    _observedMatchId == matchId && _observedMissionAttemptId == missionAttemptId;
            }
            return isConnected;
        }

        public Task<MissionPreparationConfirmation> IdentifyHeartNineOwnerAsync(
            HeartNineIdentificationSubmission submission, int participantUserId)
        {
            HeartNineIdentificationSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            return RequestPreparationAsync(channel => channel.IdentifyHeartNineOwner(contract, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<MissionPreparationConfirmation> AssignMissionTrickDistributionAsync(
            MissionTrickDistributionSubmission submission, int participantUserId)
        {
            MissionTrickDistributionSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            return RequestPreparationAsync(
                channel => channel.AssignMissionTrickDistribution(contract, participantUserId), submission.LobbyCode,
                participantUserId);
        }

        public Task<MissionPreparationConfirmation> AssignMissionRoleAsync(
            MissionRoleAssignmentSubmission submission, int participantUserId)
        {
            MissionRoleAssignmentSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            return RequestPreparationAsync(channel => channel.AssignMissionRole(contract, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public Task<MissionPreparationConfirmation> RespondToBlindObjectivesAsync(
            BlindObjectiveResponseSubmission submission, int participantUserId)
        {
            BlindObjectiveResponseSubmissionContract contract =
                MissionPreparationContractMapper.MapToContract(submission);

            return RequestPreparationAsync(channel => channel.RespondToBlindObjectives(contract, participantUserId),
                submission.LobbyCode, participantUserId);
        }

        public async Task<PlayerMatchSnapshot> GetPlayerMatchAsync(string lobbyCode, int participantUserId)
        {
            PlayerMatchSnapshotContract match = await ExecuteMatchOperationAsync(
                channel => channel.GetPlayerMatch(lobbyCode, participantUserId), lobbyCode, participantUserId);
            PlayerMatchSnapshot snapshot = PlayerMatchContractMapper.MapMatch(match);
            lock (_matchPresenceGate)
            {
                _observedMatchId = snapshot.MatchId;
                _observedMissionAttemptId = snapshot.MissionPreparation.MissionAttemptId;
            }
            return snapshot;
        }

        public async Task<RadioCommunicationConfirmation> SubmitRadioCommunicationAsync(
            RadioCommunicationSubmission submission, int participantUserId)
        {
            RadioCommunicationSubmissionContract contract = RadioCommunicationContractMapper.MapToContract(submission);
            RadioCommunicationConfirmationContract confirmation = await ExecuteMatchOperationAsync(
                channel => channel.SubmitRadioCommunication(contract, participantUserId), submission.LobbyCode,
                participantUserId);

            return RadioCommunicationContractMapper.MapConfirmation(confirmation);
        }

        public async Task<CardPlayDecision> PlayCardAsync(CardPlaySubmission cardPlaySubmission, int participantUserId)
        {
            CardPlaySubmissionContract contract = MatchDecisionContractMapper.MapToContract(cardPlaySubmission);
            CardPlayDecisionContract decision = await ExecuteMatchOperationAsync(
                channel => channel.PlayCard(contract, participantUserId), cardPlaySubmission.LobbyCode,
                participantUserId);

            return MatchDecisionContractMapper.MapCardPlayDecision(decision);
        }

        public async Task<MissionObjectiveDraftDecision> ProcessObjectiveDraftActionAsync(
            MissionObjectiveDraftSubmission submission, int participantUserId)
        {
            MissionObjectiveDraftSubmissionContract contract = MatchDecisionContractMapper.MapToContract(submission);
            MissionObjectiveDraftDecisionContract decision = await ExecuteMatchOperationAsync(
                channel => channel.ProcessObjectiveDraftAction(contract, participantUserId), submission.LobbyCode,
                participantUserId);

            return MatchDecisionContractMapper.MapDraftDecision(decision);
        }

        public async Task<MissionRetryDecision> ConfirmMissionRetryAsync(MissionRetrySubmission submission,
            int participantUserId)
        {
            MissionRetrySubmissionContract contract = MatchDecisionContractMapper.MapToContract(submission);
            MissionRetryDecisionContract decision = await ExecuteMatchOperationAsync(
                channel => channel.ConfirmMissionRetry(contract, participantUserId), submission.LobbyCode,
                participantUserId);

            return MatchDecisionContractMapper.MapRetryDecision(decision);
        }

        public async Task<DistressSignalConfirmation> SubmitDistressSignalAsync(DistressSignalSubmission submission,
            int participantUserId)
        {
            DistressSignalSubmissionContract contract = DistressSignalContractMapper.MapToContract(submission);
            DistressSignalConfirmationContract confirmation = await ExecuteMatchOperationAsync(
                channel => channel.SubmitDistressSignal(contract, participantUserId), submission.LobbyCode,
                participantUserId);

            return DistressSignalContractMapper.MapConfirmation(confirmation);
        }

        public async Task<LeaveMatchConfirmation> LeaveMatchAsync(string lobbyCode, int participantUserId)
        {
            LeaveMatchConfirmationContract confirmation = await ExecuteMatchOperationAsync(
                channel => channel.LeaveMatch(lobbyCode, participantUserId), lobbyCode, participantUserId);

            ResetObservedMatch();
            return MatchDepartureContractMapper.MapLeaveConfirmation(confirmation);
        }

        public async Task<DepartureResolutionConfirmation> SubmitDepartureResolutionVoteAsync(
            DepartureResolutionVoteSubmission submission, int participantUserId)
        {
            DepartureResolutionVoteSubmissionContract contract = MatchDepartureContractMapper.MapToContract(submission);
            DepartureResolutionConfirmationContract confirmation = await ExecuteMatchOperationAsync(
                channel => channel.SubmitDepartureResolutionVote(contract, participantUserId), submission.LobbyCode,
                participantUserId);

            return MatchDepartureContractMapper.MapVoteConfirmation(confirmation);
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

        public void Dispose()
        {
            // The gate is not disposed because a running request must still release it; its wait handle is never
            // created, so it holds no unmanaged resources.
            _isDisposed = true;
        }

        private async Task<MissionPreparationConfirmation> RequestPreparationAsync(
            Func<ILobbyServiceClient, MissionPreparationConfirmationContract> preparationRequest, string lobbyCode,
            int participantUserId)
        {
            MissionPreparationConfirmationContract confirmation = await ExecuteMatchOperationAsync(preparationRequest,
                lobbyCode, participantUserId);

            return MissionPreparationContractMapper.MapConfirmation(confirmation);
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

        private async Task<T> ExecuteMatchOperationAsync<T>(Func<ILobbyServiceClient, T> matchOperation,
            string lobbyCode, int participantUserId)
        {
            T matchOperationResult;
            await _matchRequestGate.WaitAsync();
            try
            {
                matchOperationResult = await Task.Run(() => InvokeMatchOperation(matchOperation, lobbyCode,
                    participantUserId));
            }
            catch (FaultException<MatchAccessFaultContract> ex)
            {
                throw CreateAccessDeniedException(ex);
            }
            catch (FaultException<RadioCommunicationFaultContract> ex)
            {
                throw CreateRadioFailureException(ex);
            }
            catch (FaultException<MissionPreparationFaultContract> ex)
            {
                throw CreatePreparationFailureException(ex);
            }
            catch (FaultException<DistressSignalFaultContract> ex)
            {
                throw CreateDistressFailureException(ex);
            }
            catch (FaultException<DepartureResolutionFaultContract> ex)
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
            catch (ObjectDisposedException ex)
            {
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

        private T InvokeMatchOperation<T>(Func<ILobbyServiceClient, T> matchOperation, string lobbyCode,
            int participantUserId)
        {
            EnsureIsNotDisposed();
            ILobbyServiceClient client = OpenMatchParticipantChannel(lobbyCode, participantUserId);
            EnsureIsNotDisposed();
            return matchOperation(client);
        }

        private void EnsureIsNotDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(LobbyMatchClient));
            }
        }

        private ILobbyServiceClient OpenMatchParticipantChannel(string lobbyCode, int participantUserId)
        {
            ILobbyServiceClient client = _clientAccessor();
            bool isChannelReplaced = client == null || client.State == CommunicationState.Faulted ||
                client.State == CommunicationState.Closed;
            _ensureClientIsOpen();
            client = _clientAccessor();
            EnsureIsNotDisposed();
            if (isChannelReplaced || _registeredMatchLobbyCode != lobbyCode)
            {
                LobbyResultContract entryResponse = client.JoinLobbyByCode(lobbyCode, participantUserId);
                LobbyResult entryDecision = LobbyContractMapper.MapLobbyResult(entryResponse);
                UserSession.Current.PreserveGuestIdentity(entryDecision);
                if (!entryDecision.IsSuccess)
                {
                    throw CreateMatchUnavailableException();
                }

                if (entryDecision.Lobby == null || entryDecision.Lobby.Status != LobbyStatusInGame)
                {
                    LeaveUnexpectedLobbySafely(client, lobbyCode, UserSession.Current.EnsureActiveUserId());
                    throw CreateMatchUnavailableException();
                }

                _registeredMatchLobbyCode = lobbyCode;
            }
            return client;
        }

        private static MatchClientException CreateMatchUnavailableException()
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.MatchUnavailable,
                Message = MatchUnavailableFaultMessage
            });
        }

        private static MatchClientException CreateAccessDeniedException(FaultException<MatchAccessFaultContract> ex)
        {
            MatchAccessFault accessFault = MatchFailureContractMapper.MapAccessFault(ex.Detail);

            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.AccessDenied,
                Message = ex.Message,
                AccessFailureReason = accessFault?.FailureReason,
                AccessFault = accessFault
            }, ex);
        }

        private static MatchClientException CreateRadioFailureException(
            FaultException<RadioCommunicationFaultContract> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.RadioCommunicationRejected,
                Message = ex.Message,
                RadioFailureReason = MatchFailureContractMapper.MapRadioFailure(ex.Detail)
            }, ex);
        }

        private static MatchClientException CreatePreparationFailureException(
            FaultException<MissionPreparationFaultContract> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.MissionPreparationRejected,
                Message = ex.Message,
                PreparationFailureReason = MatchFailureContractMapper.MapPreparationFailure(ex.Detail)
            }, ex);
        }

        private static MatchClientException CreateDistressFailureException(
            FaultException<DistressSignalFaultContract> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.DistressSignalRejected,
                Message = ex.Message,
                DistressFailureReason = MatchFailureContractMapper.MapDistressFailure(ex.Detail)
            }, ex);
        }

        private static MatchClientException CreateDepartureFailureException(
            FaultException<DepartureResolutionFaultContract> ex)
        {
            return new MatchClientException(new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.DepartureResolutionRejected,
                Message = ex.Message,
                DepartureFailureReason = MatchFailureContractMapper.MapDepartureFailure(ex.Detail)
            }, ex);
        }

        private static void LeaveUnexpectedLobbySafely(ILobbyServiceClient client, string lobbyCode,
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
    }
}
