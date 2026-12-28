using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;
using ContractActionType = Services.DataContracts.DistressSignalActionType;
using ContractPassDirection = Services.DataContracts.DistressPassDirection;

namespace Services.Services
{
    public sealed class LobbyDistressSignalService
    {
        private const int MaximumMatchActionLobbyCodeLength = 16;

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchActionCallbackSet _callbacks;
        private readonly MatchOperationExecutor _operationExecutor;

        internal LobbyDistressSignalService(ILobbyUseCase lobbyUseCase, LobbyMatchActionCallbackSet callbacks,
            MatchOperationExecutor operationExecutor)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
            _operationExecutor = operationExecutor;
        }

        public DistressSignalConfirmation SubmitDistressSignal(DistressSignalSubmission submission,
            int participantUserId)
        {
            if (!IsSubmissionValid(submission))
            {
                throw CreateDistressFault(DistressSignalFailureReason.InvalidSubmission);
            }

            _callbacks.EnsureSessionBudget();
            _callbacks.EnsureParticipantAllowed(submission.LobbyCode, participantUserId);

            DistressSignalCommit signalCommit = ExecuteDistressSignal(submission, participantUserId);

            if (signalCommit.Rejection != DistressSignalRejection.None)
            {
                throw CreateDistressFault(DistressSignalMapper.MapRejection(signalCommit.Rejection));
            }

            if (signalCommit.HasStateChanged)
            {
                _callbacks.BroadcastMatchStateChanged(submission.LobbyCode, signalCommit.CommittedMatchStateVersion);
            }

            return new DistressSignalConfirmation
            {
                IsExecuted = signalCommit.IsExecuted,
                CommittedMatchStateVersion = signalCommit.CommittedMatchStateVersion
            };
        }

        private DistressSignalCommit ExecuteDistressSignal(DistressSignalSubmission submission, int participantUserId)
        {
            return _operationExecutor.Execute(() => _lobbyUseCase.Match.SubmitDistressSignal(
                DistressSignalMapper.MapSubmission(submission), participantUserId),
                nameof(DistressSignalFailureReason.OperationUnavailable));
        }

        private static bool IsSubmissionValid(DistressSignalSubmission submission)
        {
            bool isValid = false;

            if (submission is not null)
            {
                bool hasLobbyCode = !string.IsNullOrWhiteSpace(submission.LobbyCode);
                bool isLobbyCodeWithinLimit = hasLobbyCode
                    && (submission.LobbyCode.Length <= MaximumMatchActionLobbyCodeLength);

                bool isDefinedActionType = Enum.IsDefined(typeof(ContractActionType), submission.ActionType);
                bool hasValidActionType = isDefinedActionType
                    && (submission.ActionType != ContractActionType.None);

                bool hasValidDirection = Enum.IsDefined(typeof(ContractPassDirection), submission.SelectedDirection);

                isValid = isLobbyCodeWithinLimit
                    && hasValidActionType
                    && hasValidDirection;
            }

            return isValid;
        }

        private static FaultException<DistressSignalFault> CreateDistressFault(DistressSignalFailureReason reason)
        {
            return new FaultException<DistressSignalFault>(new DistressSignalFault { FailureReason = reason });
        }
    }
}
