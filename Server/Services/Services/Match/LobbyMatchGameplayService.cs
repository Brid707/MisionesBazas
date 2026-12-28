using System.ServiceModel;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;

namespace Services.Services
{
    public sealed class LobbyMatchGameplayService
    {
        private const int MaximumLobbyCodeLength = 16;
        private const string FaultMatchUnavailable = "MatchUnavailable";
        private const string FaultInvalidSubmission = "InvalidSubmission";
        private const string MissionEvaluationUnavailableCode = "MissionEvaluationUnavailable";

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchActionCallbackSet _callbacks;
        private readonly MatchOperationExecutor _operationExecutor;

        internal LobbyMatchGameplayService(ILobbyUseCase lobbyUseCase, LobbyMatchActionCallbackSet callbacks,
            MatchOperationExecutor operationExecutor)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
            _operationExecutor = operationExecutor;
        }

        public PlayerMatchSnapshot GetPlayerMatch(string lobbyCode, int participantUserId)
        {
            _callbacks.EnsureParticipantAllowed(lobbyCode, participantUserId);
            Application.Models.PlayerMatchSnapshot participantSnapshot = _lobbyUseCase.Match.GetPlayerMatch(
                lobbyCode, participantUserId);

            if (participantSnapshot == null)
            {
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = FaultMatchUnavailable
                }, new FaultReason(FaultMatchUnavailable));
            }

            return MatchGameplayMapper.MapSnapshot(participantSnapshot);
        }

        public CardPlayDecision PlayCard(CardPlaySubmission cardPlaySubmission, int participantUserId)
        {
            if (cardPlaySubmission == null || string.IsNullOrWhiteSpace(cardPlaySubmission.LobbyCode) ||
                cardPlaySubmission.LobbyCode.Length > MaximumLobbyCodeLength)
            {
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = FaultInvalidSubmission
                }, new FaultReason(FaultInvalidSubmission));
            }

            _callbacks.EnsureParticipantAllowed(cardPlaySubmission.LobbyCode, participantUserId);

            CardPlayDecision playDecision = _operationExecutor.Execute(
                () => MatchGameplayMapper.MapCardPlayDecision(_lobbyUseCase.Match.PlayCard(
                    MatchGameplayMapper.MapCardPlaySubmission(cardPlaySubmission), participantUserId)),
                MissionEvaluationUnavailableCode);

            if (playDecision.IsAccepted)
            {
                _callbacks.BroadcastMatchStateChanged(cardPlaySubmission.LobbyCode,
                    playDecision.CommittedMatchStateVersion);
            }

            return playDecision;
        }
    }
}
