using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;

namespace Services.Services
{
    public sealed class LobbyObjectiveDraftService
    {
        private const int MaximumMatchActionLobbyCodeLength = 16;
        private const string FaultInvalidSubmission = "InvalidSubmission";

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchActionCallbackSet _callbacks;

        internal LobbyObjectiveDraftService(ILobbyUseCase lobbyUseCase, LobbyMatchActionCallbackSet callbacks)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
        }

        public MissionObjectiveDraftDecision ProcessObjectiveDraftAction(MissionObjectiveDraftSubmission submission,
            int participantUserId)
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

            ObjectiveDraftDecision decision = _lobbyUseCase.Match.ProcessObjectiveDraftAction(
                MissionObjectiveDraftMapper.MapSubmission(submission), participantUserId);

            if (decision.HasStateChanged)
            {
                _callbacks.BroadcastMatchStateChanged(submission.LobbyCode, decision.CommittedMatchStateVersion);
            }

            return MissionObjectiveDraftMapper.MapDecision(decision);
        }
    }
}
