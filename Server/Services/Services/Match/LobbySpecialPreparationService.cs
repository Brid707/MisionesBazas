using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;
using ContractBlindResponse = Services.DataContracts.BlindObjectiveResponse;

namespace Services.Services
{
    public sealed class LobbySpecialPreparationService
    {
        private const int MaximumMatchActionLobbyCodeLength = 16;

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchActionCallbackSet _callbacks;
        private readonly MatchOperationExecutor _operationExecutor;

        internal LobbySpecialPreparationService(ILobbyUseCase lobbyUseCase, LobbyMatchActionCallbackSet callbacks,
            MatchOperationExecutor operationExecutor)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
            _operationExecutor = operationExecutor;
        }

        public MissionPreparationConfirmation IdentifyHeartNineOwner(HeartNineIdentificationSubmission submission,
            int participantUserId)
        {
            if (submission == null)
            {
                throw CreatePreparationFault(MissionPreparationFailureReason.InvalidSubmission);
            }

            return CommitMissionPreparation(MissionPreparationMapper.MapSubmission(submission), participantUserId);
        }

        public MissionPreparationConfirmation AssignMissionTrickDistribution(MissionTrickDistributionSubmission
            submission, int participantUserId)
        {
            if (submission == null)
            {
                throw CreatePreparationFault(MissionPreparationFailureReason.InvalidSubmission);
            }

            return CommitMissionPreparation(MissionPreparationMapper.MapSubmission(submission), participantUserId);
        }

        public MissionPreparationConfirmation AssignMissionRole(MissionRoleAssignmentSubmission submission,
            int participantUserId)
        {
            if (submission == null)
            {
                throw CreatePreparationFault(MissionPreparationFailureReason.InvalidSubmission);
            }

            return CommitMissionPreparation(MissionPreparationMapper.MapSubmission(submission), participantUserId);
        }

        public MissionPreparationConfirmation RespondToBlindObjectives(BlindObjectiveResponseSubmission submission,
            int participantUserId)
        {
            if (submission == null || (submission.Response != ContractBlindResponse.Yes &&
                submission.Response != ContractBlindResponse.No))
            {
                throw CreatePreparationFault(MissionPreparationFailureReason.InvalidSubmission);
            }

            return CommitMissionPreparation(MissionPreparationMapper.MapSubmission(submission), participantUserId);
        }

        private MissionPreparationConfirmation CommitMissionPreparation(MissionPreparationRequest request,
            int participantUserId)
        {
            if (string.IsNullOrWhiteSpace(request.LobbyCode) ||
                request.LobbyCode.Length > MaximumMatchActionLobbyCodeLength)
            {
                throw CreatePreparationFault(MissionPreparationFailureReason.InvalidSubmission);
            }

            _callbacks.EnsureSessionBudget();
            _callbacks.EnsureParticipantAllowed(request.LobbyCode, participantUserId);

            MissionPreparationCommit commit = ExecuteMissionPreparation(request, participantUserId);

            if (commit.Rejection != MissionPreparationRejection.None)
            {
                throw CreatePreparationFault(MissionPreparationMapper.MapRejection(commit.Rejection));
            }

            if (commit.HasStateChanged)
            {
                _callbacks.BroadcastMatchStateChanged(request.LobbyCode, commit.CommittedMatchStateVersion);
            }

            return new MissionPreparationConfirmation
            {
                MissionPreparationSubmissionId = commit.MissionPreparationSubmissionId,
                CommittedMatchStateVersion = commit.CommittedMatchStateVersion
            };
        }

        private MissionPreparationCommit ExecuteMissionPreparation(MissionPreparationRequest request,
            int participantUserId)
        {
            return _operationExecutor.Execute(
                () => _lobbyUseCase.Match.ProcessMissionPreparation(request, participantUserId),
                nameof(MissionPreparationFailureReason.OperationUnavailable));
        }

        private static FaultException<MissionPreparationFault>
            CreatePreparationFault(MissionPreparationFailureReason reason)
        {
            return new FaultException<MissionPreparationFault>(new MissionPreparationFault { FailureReason = reason });
        }
    }
}
