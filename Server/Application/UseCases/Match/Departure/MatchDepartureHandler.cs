using System;
using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Logging.Abstractions.Ports;
using TrickTakingMissions.Rules.Enums;

namespace Application.UseCases
{
    internal sealed class MatchDepartureHandler
    {
        private const int MaximumLobbyCodeLength = 16;
        private const string ParticipantLeftMatchTemplate =
            "Participant {UserId} left match {MatchId} in lobby {LobbyCode}. Resolution={ResolutionStatus}.";
        private const string DepartureResolutionVoteTemplate =
            "Match {MatchId} resolved participant departure with status {ResolutionStatus}.";

        private readonly IMatchStateStore _matchStateStore;
        private readonly IMissionDeckDealer _missionDeckDealer;
        private readonly ILoggerService _logger;

        public MatchDepartureHandler(IMatchStateStore matchStateStore, IMissionDeckDealer missionDeckDealer,
            ILoggerService logger)
        {
            _matchStateStore = matchStateStore;
            _missionDeckDealer = missionDeckDealer;
            _logger = logger;
        }

        public MatchDepartureOutcome LeaveMatch(string lobbyCode, int participantUserId)
        {
            var matchDepartureOutcome = new MatchDepartureOutcome
            {
                IsProcessed = false,
                ResolutionStatus = MatchDepartureResolutionStatus.None,
                DepartedUserId = participantUserId
            };

            if (!string.IsNullOrWhiteSpace(lobbyCode) && lobbyCode.Length <= MaximumLobbyCodeLength)
            {
                MatchState matchState = _matchStateStore.FindMatch(lobbyCode);

                if (matchState != null)
                {
                    matchDepartureOutcome = ExecuteLeaveUnderLock(lobbyCode, matchState, participantUserId);
                }
            }

            return matchDepartureOutcome;
        }

        public DepartureResolutionCommit SubmitDepartureResolutionVote(DepartureResolutionRequest request,
            int participantUserId)
        {
            DepartureResolutionCommit departureResolutionCommit = CreateRejectedCommit(
                DepartureResolutionRejection.InvalidSubmission, 0);

            if (IsValidVoteRequest(request))
            {
                MatchState matchState = _matchStateStore.FindMatch(request.LobbyCode);
                departureResolutionCommit = CreateRejectedCommit(DepartureResolutionRejection.MatchUnavailable, 0);

                if (matchState != null)
                {
                    departureResolutionCommit = ExecuteVoteUnderLock(matchState, request, participantUserId);
                }
            }

            return departureResolutionCommit;
        }

        private MatchDepartureOutcome ExecuteLeaveUnderLock(string lobbyCode, MatchState matchState,
            int participantUserId)
        {
            MatchDepartureOutcome matchDepartureOutcome;

            lock (matchState)
            {
                matchDepartureOutcome = ProcessLeaveUnderLock(matchState, participantUserId);
            }

            if (matchDepartureOutcome.IsProcessed && matchDepartureOutcome.ShouldRemoveMatch)
            {
                _matchStateStore.HasRemovedMatch(lobbyCode);
            }

            if (matchDepartureOutcome.IsProcessed)
            {
                _logger.Information(ParticipantLeftMatchTemplate, participantUserId, matchState.MatchId, lobbyCode,
                    matchDepartureOutcome.ResolutionStatus);
            }

            return matchDepartureOutcome;
        }

        private DepartureResolutionCommit ExecuteVoteUnderLock(MatchState matchState,
            DepartureResolutionRequest request, int participantUserId)
        {
            DepartureResolutionCommit departureResolutionCommit;

            lock (matchState)
            {
                departureResolutionCommit = ProcessVoteUnderLock(matchState, request, participantUserId);
            }

            if (departureResolutionCommit.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby)
            {
                _matchStateStore.HasRemovedMatch(request.LobbyCode);
            }

            if (departureResolutionCommit.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby ||
                departureResolutionCommit.ResolutionStatus == MatchDepartureResolutionStatus.RestartedWithThreePlayers)
            {
                _logger.Information(DepartureResolutionVoteTemplate, matchState.MatchId,
                    departureResolutionCommit.ResolutionStatus);
            }

            return departureResolutionCommit;
        }

        private static MatchDepartureOutcome ProcessLeaveUnderLock(MatchState matchState, int participantUserId)
        {
            var matchDepartureOutcome = new MatchDepartureOutcome
            {
                IsProcessed = false,
                ResolutionStatus = MatchDepartureResolutionStatus.None,
                DepartedUserId = participantUserId,
                CommittedMatchStateVersion = matchState.MatchStateVersion
            };
            int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);

            if (participantSeat >= 0 && !matchState.DepartureState.HasDeparted(participantUserId))
            {
                matchDepartureOutcome = ApplyParticipantDeparture(matchState, participantUserId);
            }

            return matchDepartureOutcome;
        }

        private static MatchDepartureOutcome ApplyParticipantDeparture(MatchState matchState, int participantUserId)
        {
            matchState.DepartureState.MarkDeparted(participantUserId);
            matchState.ReconnectionState.RemoveParticipant(participantUserId);
            int[] remainingParticipants = GetRemainingParticipants(matchState);
            MatchDepartureOutcome matchDepartureOutcome;

            if (IsMatchTerminated(matchState))
            {
                matchDepartureOutcome = BuildTerminatedExitOutcome(
                    matchState, participantUserId, remainingParticipants.Length == 0);
            }
            else if (DisconnectionPolicyRules.ShouldReturnToLobbyImmediately(remainingParticipants.Length))
            {
                matchState.DepartureState.Clear();
                matchState.ReconnectionState.Clear();
                matchState.MatchStateVersion++;
                matchDepartureOutcome = new MatchDepartureOutcome
                {
                    IsProcessed = true,
                    ResolutionStatus = MatchDepartureResolutionStatus.ReturnedToLobby,
                    DepartedUserId = participantUserId,
                    CommittedMatchStateVersion = matchState.MatchStateVersion,
                    ShouldRemoveMatch = true
                };
            }
            else
            {
                StartVotingPauseIfNeeded(matchState, participantUserId);
                matchDepartureOutcome = new MatchDepartureOutcome
                {
                    IsProcessed = true,
                    ResolutionStatus = MatchDepartureResolutionStatus.VotingResolution,
                    DepartedUserId = participantUserId,
                    CommittedMatchStateVersion = matchState.MatchStateVersion,
                    ShouldRemoveMatch = false
                };
            }

            return matchDepartureOutcome;
        }

        private static MatchDepartureOutcome BuildTerminatedExitOutcome(MatchState matchState, int participantUserId,
            bool hasNoRemainingParticipants)
        {
            if (hasNoRemainingParticipants)
            {
                matchState.DepartureState.Clear();
                matchState.MatchStateVersion++;
            }

            return new MatchDepartureOutcome
            {
                IsProcessed = true,
                ResolutionStatus = MatchDepartureResolutionStatus.TerminatedMatchExit,
                DepartedUserId = participantUserId,
                CommittedMatchStateVersion = matchState.MatchStateVersion,
                ShouldRemoveMatch = hasNoRemainingParticipants
            };
        }

        internal static bool IsMatchTerminated(MatchState matchState)
        {
            bool hasTerminalTransitionStatus =
                matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.CampaignCompleted ||
                matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.AttemptLimitReached ||
                matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.MissionUnavailable;

            return hasTerminalTransitionStatus || IsTerminalFinishedAttempt(matchState);
        }

        private static bool IsTerminalFinishedAttempt(MatchState matchState)
        {
            bool isTerminal = false;
            MissionAttemptState attempt = matchState.MissionAttempt;

            if (attempt != null && attempt.Phase == MissionAttemptPhase.Finished)
            {
                if (attempt.Status == MissionAttemptStatus.Succeeded)
                {
                    int destinationMission = MissionProgressionRules.AdvanceToNextMission(
                        attempt.MissionNumber, matchState.TargetMissionCount);
                    isTerminal = destinationMission == attempt.MissionNumber ||
                        !MissionAttemptPreparation.CanPrepareMission(destinationMission);
                }
                else if (attempt.Status == MissionAttemptStatus.Failed)
                {
                    isTerminal = attempt.MissionAttemptId >= int.MaxValue ||
                        attempt.AttemptNumber >= int.MaxValue;
                }
            }

            return isTerminal;
        }

        private static void StartVotingPauseIfNeeded(MatchState matchState, int participantUserId)
        {
            if (!matchState.DepartureState.IsVotingActive)
            {
                MissionAttemptPhase previousPhase = matchState.ReconnectionState.IsPauseActive
                    ? matchState.ReconnectionState.PhaseBeforePause
                    : matchState.MissionAttempt.Phase;
                matchState.DepartureState.BeginVoting(participantUserId, previousPhase);
                matchState.ResetDistressState();
                matchState.CommitMissionAttemptUpdate(matchState.MissionAttempt with
                {
                    Phase = MissionAttemptPhase.PausedByDisconnection
                });
            }
        }

        private DepartureResolutionCommit ProcessVoteUnderLock(MatchState matchState,
            DepartureResolutionRequest request, int participantUserId)
        {
            DepartureResolutionRejection rejection = ValidateVoteUnderLock(matchState, request, participantUserId);
            DepartureResolutionCommit departureResolutionCommit = CreateRejectedCommit(
                rejection, matchState.MatchStateVersion);

            if (rejection == DepartureResolutionRejection.None)
            {
                int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);
                matchState.DepartureState.RecordVote((byte)participantSeat, request.SelectedOption);
                departureResolutionCommit = ResolveRecordedVotes(matchState);
            }

            return departureResolutionCommit;
        }

        private DepartureResolutionCommit ResolveRecordedVotes(MatchState matchState)
        {
            int[] remainingParticipants = GetRemainingParticipants(matchState);
            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(
                matchState.DepartureState.VotesBySeat, remainingParticipants.Length);
            DepartureResolutionCommit departureResolutionCommit;

            if (decision == DisconnectionResolutionOption.ReturnToLobby)
            {
                matchState.DepartureState.Clear();
                matchState.MatchStateVersion++;
                departureResolutionCommit = CreateAcceptedVoteCommit(MatchDepartureResolutionStatus.ReturnedToLobby,
                    matchState.MatchStateVersion);
            }
            else if (decision == DisconnectionResolutionOption.RestartMissionWithThreePlayers)
            {
                RestartMissionWithThreePlayers(matchState, remainingParticipants);
                departureResolutionCommit = CreateAcceptedVoteCommit(
                    MatchDepartureResolutionStatus.RestartedWithThreePlayers, matchState.MatchStateVersion);
            }
            else
            {
                matchState.MatchStateVersion++;
                departureResolutionCommit = CreateAcceptedVoteCommit(MatchDepartureResolutionStatus.VotingResolution,
                    matchState.MatchStateVersion);
            }

            return departureResolutionCommit;
        }

        private void RestartMissionWithThreePlayers(MatchState matchState, int[] remainingParticipants)
        {
            int nextAttemptNumber = matchState.MissionAttempt.AttemptNumber < int.MaxValue
                ? MissionProgressionRules.RestartAttempt(matchState.MissionAttempt.AttemptNumber)
                : int.MaxValue;
            PreparedMissionAttempt preparedAttempt = MissionAttemptPreparation.Prepare(
                new MissionAttemptPreparationContext
                {
                    MissionNumber = matchState.MissionAttempt.MissionNumber,
                    MissionAttemptId = matchState.MissionAttempt.MissionAttemptId + 1,
                    AttemptNumber = nextAttemptNumber,
                    ParticipantUserIds = remainingParticipants
                }, _missionDeckDealer);
            matchState.RestartAttemptWithRemainingParticipants(remainingParticipants, preparedAttempt);
        }

        private static DepartureResolutionRejection ValidateVoteUnderLock(MatchState matchState,
            DepartureResolutionRequest request, int participantUserId)
        {
            DepartureResolutionRejection rejection = ValidateVoterIdentity(matchState, request, participantUserId);

            if (rejection == DepartureResolutionRejection.None)
            {
                int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);
                rejection = ValidateVoteWindow(matchState, request, participantSeat);
            }

            return rejection;
        }

        private static DepartureResolutionRejection ValidateVoterIdentity(MatchState matchState,
            DepartureResolutionRequest request, int participantUserId)
        {
            DepartureResolutionRejection rejection = DepartureResolutionRejection.None;
            int participantSeat = Array.IndexOf(matchState.ParticipantUserIds, participantUserId);

            if (participantSeat < 0 || matchState.DepartureState.HasDeparted(participantUserId) ||
                request.MatchId != matchState.MatchId)
            {
                rejection = DepartureResolutionRejection.ParticipantNotAllowed;
            }
            else if (matchState.MissionAttempt == null ||
                request.MissionAttemptId != matchState.MissionAttempt.MissionAttemptId)
            {
                rejection = DepartureResolutionRejection.WrongMissionAttempt;
            }

            return rejection;
        }

        private static DepartureResolutionRejection ValidateVoteWindow(MatchState matchState,
            DepartureResolutionRequest request, int participantSeat)
        {
            DepartureResolutionRejection rejection = DepartureResolutionRejection.None;

            if (!matchState.DepartureState.IsVotingActive ||
                matchState.MissionAttempt.Phase != MissionAttemptPhase.PausedByDisconnection)
            {
                rejection = DepartureResolutionRejection.VotingNotActive;
            }
            else if (matchState.DepartureState.VotesBySeat.ContainsKey((byte)participantSeat))
            {
                rejection = DepartureResolutionRejection.AlreadyVoted;
            }
            else if (request.ExpectedMatchStateVersion != matchState.MatchStateVersion)
            {
                rejection = DepartureResolutionRejection.StaleMatchState;
            }

            return rejection;
        }

        private static bool IsValidVoteRequest(DepartureResolutionRequest request)
        {
            return request != null &&
                !string.IsNullOrWhiteSpace(request.LobbyCode) &&
                request.LobbyCode.Length <= MaximumLobbyCodeLength &&
                (request.SelectedOption == DisconnectionResolutionOption.RestartMissionWithThreePlayers ||
                    request.SelectedOption == DisconnectionResolutionOption.ReturnToLobby);
        }

        private static int[] GetRemainingParticipants(MatchState matchState)
        {
            return matchState.ParticipantUserIds
                .Where(id => !matchState.DepartureState.HasDeparted(id))
                .ToArray();
        }

        private static DepartureResolutionCommit CreateAcceptedVoteCommit(
            MatchDepartureResolutionStatus resolutionStatus, long committedMatchStateVersion)
        {
            return new DepartureResolutionCommit
            {
                Rejection = DepartureResolutionRejection.None,
                HasStateChanged = true,
                ResolutionStatus = resolutionStatus,
                CommittedMatchStateVersion = committedMatchStateVersion
            };
        }

        private static DepartureResolutionCommit CreateRejectedCommit(DepartureResolutionRejection rejection,
            long committedMatchStateVersion)
        {
            return new DepartureResolutionCommit
            {
                Rejection = rejection,
                HasStateChanged = false,
                ResolutionStatus = MatchDepartureResolutionStatus.None,
                CommittedMatchStateVersion = committedMatchStateVersion
            };
        }
    }
}
