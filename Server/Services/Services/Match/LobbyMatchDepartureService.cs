using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.DataContracts;
using Services.Mapping;

namespace Services.Services
{
    public sealed class LobbyMatchDepartureService
    {
        private const int MaximumLobbyCodeLength = 16;
        private const string FaultInvalidSubmission = "InvalidSubmission";

        private readonly ILobbyUseCase _lobbyUseCase;
        private readonly LobbyMatchDepartureCallbacks _callbacks;

        internal LobbyMatchDepartureService(ILobbyUseCase lobbyUseCase, LobbyMatchDepartureCallbacks callbacks)
        {
            _lobbyUseCase = lobbyUseCase;
            _callbacks = callbacks;
        }

        public LeaveMatchConfirmation LeaveMatch(string lobbyCode, int participantUserId)
        {
            if (string.IsNullOrWhiteSpace(lobbyCode) || lobbyCode.Length > MaximumLobbyCodeLength)
            {
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = FaultInvalidSubmission
                });
            }

            _callbacks.EnsureParticipantAllowed(lobbyCode, participantUserId);
            LobbyActionOutcome lobbyActionOutcome = _lobbyUseCase.LeaveLobby(lobbyCode, participantUserId);
            var leaveMatchConfirmation = new LeaveMatchConfirmation
            {
                IsProcessed = false,
                ResolutionStatus = MatchDepartureOutcomeStatus.None
            };

            if (lobbyActionOutcome.IsSuccess)
            {
                _callbacks.UnregisterParticipantCallback(lobbyCode, participantUserId);
                MatchDepartureOutcome matchDepartureOutcome = _lobbyUseCase.Match.LeaveMatch(
                    lobbyCode, participantUserId);
                leaveMatchConfirmation = ResolvePostLeaveNotifications(lobbyCode, lobbyActionOutcome,
                    matchDepartureOutcome);
            }

            return leaveMatchConfirmation;
        }

        public MatchDepartureOutcome HandleImplicitMatchLeave(string lobbyCode, LobbyActionOutcome lobbyActionOutcome,
            int participantUserId)
        {
            MatchDepartureOutcome matchDepartureOutcome = _lobbyUseCase.Match.LeaveMatch(
                lobbyCode, participantUserId);
            ResolvePostLeaveNotifications(lobbyCode, lobbyActionOutcome, matchDepartureOutcome);
            return matchDepartureOutcome;
        }

        public DepartureResolutionConfirmation SubmitDepartureResolutionVote(
            DepartureResolutionVoteSubmission submission, int participantUserId)
        {
            if (!IsSubmissionValid(submission))
            {
                throw CreateDepartureFault(DepartureResolutionFailureReason.InvalidSubmission);
            }

            _callbacks.EnsureSessionBudget();
            _callbacks.EnsureParticipantAllowed(submission.LobbyCode, participantUserId);
            DepartureResolutionCommit departureResolutionCommit = ExecuteVote(submission, participantUserId);

            if (departureResolutionCommit.Rejection != DepartureResolutionRejection.None)
            {
                throw CreateDepartureFault(DepartureResolutionMapper.MapRejection(
                    departureResolutionCommit.Rejection));
            }

            PublishVoteOutcome(submission.LobbyCode, departureResolutionCommit);

            return new DepartureResolutionConfirmation
            {
                ResolutionStatus = DepartureResolutionMapper.MapResolutionStatus(
                    departureResolutionCommit.ResolutionStatus),
                CommittedMatchStateVersion = departureResolutionCommit.CommittedMatchStateVersion
            };
        }

        private LeaveMatchConfirmation ResolvePostLeaveNotifications(string lobbyCode,
            LobbyActionOutcome lobbyActionOutcome, MatchDepartureOutcome matchDepartureOutcome)
        {
            if (lobbyActionOutcome.IsRoomDisbanded)
            {
                _callbacks.ForgetCallbackRoom?.Invoke(lobbyCode);
            }
            else if (matchDepartureOutcome.IsProcessed)
            {
                PublishActiveDepartureOutcome(lobbyCode, lobbyActionOutcome, matchDepartureOutcome);
            }

            return new LeaveMatchConfirmation
            {
                IsProcessed = matchDepartureOutcome.IsProcessed,
                ResolutionStatus = DepartureResolutionMapper.MapResolutionStatus(
                    matchDepartureOutcome.ResolutionStatus)
            };
        }

        private void PublishActiveDepartureOutcome(string lobbyCode, LobbyActionOutcome lobbyActionOutcome,
            MatchDepartureOutcome matchDepartureOutcome)
        {
            if (matchDepartureOutcome.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby)
            {
                LobbyActionOutcome lobbyReturnOutcome = _lobbyUseCase.ReturnLobbyToWaitingState(lobbyCode);
                _callbacks.NotifyMatchReturnedToLobby(lobbyReturnOutcome, matchDepartureOutcome.DepartedUserId);
            }
            else if (matchDepartureOutcome.ResolutionStatus == MatchDepartureResolutionStatus.VotingResolution)
            {
                _callbacks.PublishLobbyState(lobbyActionOutcome);
                _callbacks.BroadcastMatchStateChanged(lobbyCode, matchDepartureOutcome.CommittedMatchStateVersion);
            }
        }

        private void PublishVoteOutcome(string lobbyCode, DepartureResolutionCommit departureResolutionCommit)
        {
            if (departureResolutionCommit.ResolutionStatus == MatchDepartureResolutionStatus.ReturnedToLobby)
            {
                LobbyActionOutcome lobbyReturnOutcome = _lobbyUseCase.ReturnLobbyToWaitingState(lobbyCode);
                _callbacks.NotifyMatchReturnedToLobby(lobbyReturnOutcome, 0);
            }
            else if (departureResolutionCommit.HasStateChanged)
            {
                _callbacks.BroadcastMatchStateChanged(lobbyCode,
                    departureResolutionCommit.CommittedMatchStateVersion);
            }
        }

        private DepartureResolutionCommit ExecuteVote(DepartureResolutionVoteSubmission submission,
            int participantUserId)
        {
            DepartureResolutionCommit departureResolutionCommit;

            try
            {
                departureResolutionCommit = _lobbyUseCase.Match.SubmitDepartureResolutionVote(
                    DepartureResolutionMapper.MapSubmission(submission), participantUserId);
            }
            catch (ArgumentException ex)
            {
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = nameof(DepartureResolutionFailureReason.OperationUnavailable)
                }, new FaultReason(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                throw new FaultException<MatchAccessFault>(new MatchAccessFault
                {
                    FailureCode = nameof(DepartureResolutionFailureReason.OperationUnavailable)
                }, new FaultReason(ex.Message));
            }

            return departureResolutionCommit;
        }

        private static bool IsSubmissionValid(DepartureResolutionVoteSubmission submission)
        {
            return submission is not null &&
                !string.IsNullOrWhiteSpace(submission.LobbyCode) &&
                submission.LobbyCode.Length <= MaximumLobbyCodeLength &&
                Enum.IsDefined(typeof(MatchDepartureVoteOption), submission.SelectedOption) &&
                submission.SelectedOption != MatchDepartureVoteOption.None;
        }

        private static FaultException<DepartureResolutionFault> CreateDepartureFault(
            DepartureResolutionFailureReason failureReason)
        {
            return new FaultException<DepartureResolutionFault>(new DepartureResolutionFault
            {
                FailureReason = failureReason
            });
        }
    }
}
