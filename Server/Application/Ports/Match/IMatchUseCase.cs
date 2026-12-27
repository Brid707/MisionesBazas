using System;
using System.Collections.Generic;
using System.Threading;
using Application.Models;

namespace Application.Ports
{
    /// <summary>Coordinates authoritative dealing, private snapshots and atomic card plays.</summary>
    public interface IMatchUseCase
    {
        ObjectiveDraftDecision ProcessObjectiveDraftAction(ObjectiveDraftSubmission submission, int participantUserId);

        MissionRetryConfirmation ConfirmMissionRetry(MissionRetryRequest missionRetryRequest, int participantUserId);

        IReadOnlyList<MissionTransitionWork> TakeDueMissionTransitions(int maximumPreparations);

        MissionTransitionExecutionResult ExecuteScheduledMissionTransition(MissionTransitionWork transitionWork,
            CancellationToken cancellationToken);

        MissionTransitionExecutionResult ReleaseMissionTransitionReservation(MissionTransitionWork transitionWork,
            bool hasPreparationFailed);

        RadioCommunicationCommit SubmitRadioCommunication(RadioCommunicationRequest request, int participantUserId);

        MissionPreparationCommit ProcessMissionPreparation(MissionPreparationRequest request, int participantUserId);

        Guid StartMatch(MatchStartContext startContext);

        PlayerMatchSnapshot GetPlayerMatch(string lobbyCode, int participantUserId);

        CardPlayDecision PlayCard(CardPlaySubmission cardPlaySubmission, int participantUserId);

        /// <summary>
        /// Submits a distress signal pass decision, executing the card rotation when all participants agree.
        /// </summary>
        /// <param name="request">The distress signal request.</param>
        /// <param name="participantUserId">The requesting participant user identifier.</param>
        /// <returns>A commit describing acceptance and execution status.</returns>
        DistressSignalCommit SubmitDistressSignal(DistressSignalRequest request, int participantUserId);

        MatchDepartureOutcome LeaveMatch(string lobbyCode, int participantUserId);

        DepartureResolutionCommit SubmitDepartureResolutionVote(DepartureResolutionRequest request,
            int participantUserId);

        IReadOnlyList<MatchPresenceEvaluationResult> EvaluateActiveMatchPresences();

        MatchReconnectionCommit MarkParticipantReconnected(string lobbyCode, int participantUserId);
    }
}
