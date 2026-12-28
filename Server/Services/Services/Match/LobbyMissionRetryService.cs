using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;

namespace Services.Services
{
    public sealed class LobbyMissionRetryService
    {
        private const int MaximumMatchActionLobbyCodeLength = 16;
        private const string FaultInvalidSubmission = "InvalidSubmission";
        private const string MissionRetryPreparationUnavailableCode = "MissionRetryPreparationUnavailable";

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchActionCallbackSet _callbacks;
        private readonly MatchOperationExecutor _operationExecutor;

        internal LobbyMissionRetryService(ILobbyUseCase lobbyUseCase, LobbyMatchActionCallbackSet callbacks,
            MatchOperationExecutor operationExecutor)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
            _operationExecutor = operationExecutor;
        }

        public MissionRetryDecision ConfirmMissionRetry(MissionRetrySubmission submission, int participantUserId)
        {
            if (submission == null || string.IsNullOrWhiteSpace(submission.LobbyCode) ||
                submission.LobbyCode.Length > MaximumMatchActionLobbyCodeLength)
            {
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = FaultInvalidSubmission
                });
            }

            _callbacks.EnsureSessionBudget();
            _callbacks.EnsureParticipantAllowed(submission.LobbyCode, participantUserId);

            MissionRetryConfirmation confirmation = ProcessMissionRetry(submission, participantUserId);
            if (confirmation.HasStateChanged)
            {
                _callbacks.BroadcastMatchStateChanged(submission.LobbyCode, confirmation.CommittedMatchStateVersion);
            }

            return MissionRetryMapper.MapDecision(confirmation);
        }

        private MissionRetryConfirmation ProcessMissionRetry(MissionRetrySubmission submission, int participantUserId)
        {
            return _operationExecutor.Execute(() => _lobbyUseCase.Match.ConfirmMissionRetry(
                MissionRetryMapper.MapRequest(submission), participantUserId), MissionRetryPreparationUnavailableCode);
        }
    }
}
