using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;
using ContractRadioFailure = Services.DataContracts.RadioCommunicationFailureReason;
using ContractRadioMarker = Services.DataContracts.RadioCommunicationMarker;

namespace Services.Services
{
    public sealed class LobbyRadioCommunicationService
    {
        private const int MaximumMatchActionLobbyCodeLength = 16;

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchActionCallbackSet _callbacks;
        private readonly MatchOperationExecutor _operationExecutor;

        internal LobbyRadioCommunicationService(ILobbyUseCase lobbyUseCase, LobbyMatchActionCallbackSet callbacks,
            MatchOperationExecutor operationExecutor)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
            _operationExecutor = operationExecutor;
        }

        public RadioCommunicationConfirmation SubmitRadioCommunication(RadioCommunicationSubmission submission,
            int participantUserId)
        {
            if (submission == null || string.IsNullOrWhiteSpace(submission.LobbyCode) ||
                submission.LobbyCode.Length > MaximumMatchActionLobbyCodeLength ||
                !Enum.IsDefined(typeof(ContractRadioMarker), submission.SelectedMarker))
            {
                throw CreateRadioFault(ContractRadioFailure.InvalidSubmission);
            }

            _callbacks.EnsureSessionBudget();
            _callbacks.EnsureParticipantAllowed(submission.LobbyCode, participantUserId);

            RadioCommunicationCommit result = ExecuteRadioCommunication(submission, participantUserId);

            if (result.Rejection != RadioCommunicationRejection.None)
            {
                throw CreateRadioFault(RadioCommunicationMapper.MapRejection(result.Rejection));
            }

            if (result.HasStateChanged)
            {
                _callbacks.BroadcastMatchStateChanged(submission.LobbyCode, result.CommittedMatchStateVersion);
            }

            return new RadioCommunicationConfirmation
            {
                RadioCommunicationSubmissionId = result.RadioCommunicationSubmissionId,
                CommittedMatchStateVersion = result.CommittedMatchStateVersion
            };
        }

        private RadioCommunicationCommit ExecuteRadioCommunication(RadioCommunicationSubmission submission,
            int participantUserId)
        {
            return _operationExecutor.Execute(() => _lobbyUseCase.Match.SubmitRadioCommunication(
                RadioCommunicationMapper.MapSubmission(submission), participantUserId),
                nameof(ContractRadioFailure.OperationUnavailable));
        }

        private static FaultException<RadioCommunicationFault> CreateRadioFault(ContractRadioFailure reason)
        {
            return new FaultException<RadioCommunicationFault>(new RadioCommunicationFault { FailureReason = reason });
        }
    }
}
