using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.GameServices;
using Model.Services;
using ViewModel.Base;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Coordinates voting state when a 4-player match pauses after one participant leaves.</summary>
    public sealed class MatchDepartureResolutionViewModel : ViewModelBase
    {
        private const string DepartureVotesFormat = "{0} / {1}";
        private const string DepartureErrorPrefix = "Match_DepartureError_";

        private readonly MatchDepartureResolutionContext _context;

        public MatchDepartureResolutionViewModel(MatchDepartureResolutionContext context)
        {
            _context = context;
            VoteContinueWithThreePlayersCommand = new AsyncRelayCommand(
                () => SubmitVoteAsync(MatchDepartureVoteOption.RestartMissionWithThreePlayers),
                CanExecuteVote);
            VoteReturnToLobbyCommand = new AsyncRelayCommand(
                () => SubmitVoteAsync(MatchDepartureVoteOption.ReturnToLobby),
                CanExecuteVote);
        }

        public ICommand VoteContinueWithThreePlayersCommand { get; }

        public ICommand VoteReturnToLobbyCommand { get; }

        public MatchDepartureResolutionSnapshot DepartureResolution =>
            _context.SnapshotProvider()?.DepartureResolution;

        public bool IsDepartureVoteVisible => DepartureResolution?.IsVotingActive ?? false;

        public string DepartedPlayerName
        {
            get
            {
                int departedUserId = DepartureResolution?.DepartedUserId ?? 0;
                return departedUserId != 0
                    ? _context.ParticipantNameResolver(departedUserId)
                    : string.Empty;
            }
        }

        public bool HasLocalPlayerVoted
        {
            get
            {
                int[] votedUserIds = DepartureResolution?.VotedUserIds;
                return votedUserIds != null && votedUserIds.Contains(_context.ParticipantUserId);
            }
        }

        public string DepartureVotesProgressDisplay
        {
            get
            {
                int votedCount = DepartureResolution?.VotedUserIds?.Length ?? 0;
                int remainingCount = DepartureResolution?.RemainingParticipantsCount ?? 0;
                return string.Format(CultureInfo.InvariantCulture, DepartureVotesFormat, votedCount, remainingCount);
            }
        }

        public void NotifyDepartureProperties()
        {
            OnPropertyChanged(nameof(DepartureResolution));
            OnPropertyChanged(nameof(IsDepartureVoteVisible));
            OnPropertyChanged(nameof(DepartedPlayerName));
            OnPropertyChanged(nameof(HasLocalPlayerVoted));
            OnPropertyChanged(nameof(DepartureVotesProgressDisplay));
            NotifyAllCommandsCanExecuteChanged();
        }

        private bool CanExecuteVote()
        {
            return _context.CanSubmitMatchRequestProvider() && IsDepartureVoteVisible && !HasLocalPlayerVoted;
        }

        private async Task SubmitVoteAsync(MatchDepartureVoteOption selectedOption)
        {
            PlayerMatchSnapshot currentSnapshot = _context.SnapshotProvider();

            if (currentSnapshot != null && CanExecuteVote())
            {
                var submission = new DepartureResolutionVoteSubmission
                {
                    LobbyCode = _context.LobbyCode,
                    MatchId = currentSnapshot.MatchId,
                    MissionAttemptId = currentSnapshot.MissionPreparation?.MissionAttemptId ?? 0,
                    ExpectedMatchStateVersion = _context.MatchStateVersionProvider(),
                    SelectedOption = selectedOption
                };
                await SendVoteSubmissionAsync(submission);
            }
        }

        private async Task SendVoteSubmissionAsync(DepartureResolutionVoteSubmission submission)
        {
            try
            {
                DepartureResolutionConfirmation confirmation =
                    await _context.MatchClient.SubmitDepartureResolutionVoteAsync(
                        submission, _context.ParticipantUserId);

                if (confirmation != null)
                {
                    await _context.SynchronizeMatchAction();
                }
            }
            catch (MatchClientException ex) when (ex.Detail.FailureKind ==
                MatchClientFailureKind.DepartureResolutionRejected && ex.Detail.DepartureFailureReason.HasValue)
            {
                _context.SetFeedbackAction(DepartureErrorPrefix + ex.Detail.DepartureFailureReason.Value);
                await _context.SynchronizeMatchAction();
            }
        }
    }
}
