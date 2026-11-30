using System;
using System.Collections.Generic;
using Application.Models;
using Domain;
using Services.DataContracts;
using AppSnapshot = Application.Models.MatchDepartureResolutionSnapshot;
using ContractSnapshot = Services.DataContracts.MatchDepartureResolutionSnapshot;

namespace Services.Mapping
{
    internal static class DepartureResolutionMapper
    {
        private static readonly IReadOnlyDictionary<MatchDepartureVoteOption, DisconnectionResolutionOption>
            VoteOptionsByContract = new Dictionary<MatchDepartureVoteOption, DisconnectionResolutionOption>
            {
                { MatchDepartureVoteOption.None, DisconnectionResolutionOption.None },
                {
                    MatchDepartureVoteOption.RestartMissionWithThreePlayers,
                    DisconnectionResolutionOption.RestartMissionWithThreePlayers
                },
                { MatchDepartureVoteOption.ReturnToLobby, DisconnectionResolutionOption.ReturnToLobby }
            };

        private static readonly IReadOnlyDictionary<MatchDepartureResolutionStatus, MatchDepartureOutcomeStatus>
            OutcomeStatusesByApp = new Dictionary<MatchDepartureResolutionStatus, MatchDepartureOutcomeStatus>
            {
                { MatchDepartureResolutionStatus.None, MatchDepartureOutcomeStatus.None },
                { MatchDepartureResolutionStatus.VotingResolution, MatchDepartureOutcomeStatus.VotingResolution },
                { MatchDepartureResolutionStatus.ReturnedToLobby, MatchDepartureOutcomeStatus.ReturnedToLobby },
                {
                    MatchDepartureResolutionStatus.RestartedWithThreePlayers,
                    MatchDepartureOutcomeStatus.RestartedWithThreePlayers
                },
                {
                    MatchDepartureResolutionStatus.TerminatedMatchExit,
                    MatchDepartureOutcomeStatus.TerminatedMatchExit
                }
            };

        private static readonly IReadOnlyDictionary<DepartureResolutionRejection, DepartureResolutionFailureReason>
            FailuresByRejection = new Dictionary<DepartureResolutionRejection, DepartureResolutionFailureReason>
            {
                { DepartureResolutionRejection.None, DepartureResolutionFailureReason.None },
                { DepartureResolutionRejection.InvalidSubmission, DepartureResolutionFailureReason.InvalidSubmission },
                { DepartureResolutionRejection.MatchUnavailable, DepartureResolutionFailureReason.MatchUnavailable },
                {
                    DepartureResolutionRejection.ParticipantNotAllowed,
                    DepartureResolutionFailureReason.ParticipantNotAllowed
                },
                {
                    DepartureResolutionRejection.WrongMissionAttempt,
                    DepartureResolutionFailureReason.WrongMissionAttempt
                },
                { DepartureResolutionRejection.VotingNotActive, DepartureResolutionFailureReason.VotingNotActive },
                { DepartureResolutionRejection.AlreadyVoted, DepartureResolutionFailureReason.AlreadyVoted },
                { DepartureResolutionRejection.StaleMatchState, DepartureResolutionFailureReason.StaleMatchState }
            };

        internal static DepartureResolutionRequest MapSubmission(DepartureResolutionVoteSubmission submission)
        {
            return new DepartureResolutionRequest
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                SelectedOption = MapEnum(submission.SelectedOption, VoteOptionsByContract)
            };
        }

        internal static MatchDepartureOutcomeStatus MapResolutionStatus(MatchDepartureResolutionStatus resolutionStatus)
        {
            return MapEnum(resolutionStatus, OutcomeStatusesByApp);
        }

        internal static DepartureResolutionFailureReason MapRejection(DepartureResolutionRejection rejection)
        {
            DepartureResolutionFailureReason failureReason = DepartureResolutionFailureReason.InvalidSubmission;

            if (FailuresByRejection.TryGetValue(rejection, out DepartureResolutionFailureReason mappedReason))
            {
                failureReason = mappedReason;
            }

            return failureReason;
        }

        internal static ContractSnapshot MapSnapshot(AppSnapshot departureSnapshot)
        {
            ContractSnapshot mappedSnapshot = null;

            if (departureSnapshot != null)
            {
                mappedSnapshot = new ContractSnapshot
                {
                    IsVotingActive = departureSnapshot.IsVotingActive,
                    DepartedUserId = departureSnapshot.DepartedUserId,
                    RemainingParticipantsCount = departureSnapshot.RemainingParticipantsCount,
                    VotedUserIds = departureSnapshot.VotedUserIds,
                    RestartVotesCount = departureSnapshot.RestartVotesCount,
                    ReturnToLobbyVotesCount = departureSnapshot.ReturnToLobbyVotesCount
                };
            }

            return mappedSnapshot;
        }

        internal static global::Services.DataContracts.MatchReconnectionSnapshot MapReconnectionSnapshot(
            Application.Models.MatchReconnectionSnapshot reconnectionSnapshot)
        {
            global::Services.DataContracts.MatchReconnectionSnapshot mapped = null;

            if (reconnectionSnapshot != null)
            {
                mapped = new global::Services.DataContracts.MatchReconnectionSnapshot
                {
                    IsWaitingForReconnection = reconnectionSnapshot.IsWaitingForReconnection,
                    DisconnectedUserIds = reconnectionSnapshot.DisconnectedUserIds,
                    RemainingGraceSeconds = reconnectionSnapshot.RemainingGraceSeconds
                };
            }

            return mapped;
        }

        private static TTarget MapEnum<TSource, TTarget>(TSource sourceValue,
            IReadOnlyDictionary<TSource, TTarget> mappings) where TSource : struct, Enum where TTarget : struct, Enum
        {
            if (!mappings.TryGetValue(sourceValue, out TTarget mappedValue))
            {
                throw new ArgumentOutOfRangeException(nameof(sourceValue));
            }

            return mappedValue;
        }
    }
}
