using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.PlayerProfileService;
using Model.Services;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing leaderboard ranking display and statistics.
    /// </summary>
    public sealed class ScoreBoardViewModel : ViewModelBase, IDisposable
    {
        private const int DefaultLeaderboardLimit = 20;

        private readonly IPlayerProfileClient _playerProfileClient;
        private readonly IProfileImageCache _profileImageCache;
        private readonly IDialogService _dialogService;
        private UserRankingItem _firstPlace;
        private UserRankingItem _secondPlace;
        private UserRankingItem _thirdPlace;
        private bool _isBusy;
        private bool _isDisposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardViewModel"/> class.
        /// </summary>
        public ScoreBoardViewModel()
            : this(null, null, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardViewModel"/> class with a profile service client.
        /// </summary>
        /// <param name="playerProfileClient">Client used to query experience rankings from the server.</param>
        /// <param name="profileImageCache">Shared cache used to observe ranked player photos.</param>
        /// <param name="dialogService">Optional dialog service used to announce leaderboard load failures.</param>
        public ScoreBoardViewModel(IPlayerProfileClient playerProfileClient,
            IProfileImageCache profileImageCache = null, IDialogService dialogService = null)
        {
            _playerProfileClient = playerProfileClient;
            _profileImageCache = profileImageCache;
            _dialogService = dialogService;
            Rankings = new ObservableCollection<UserRankingItem>();
            RemainingRankings = new ObservableCollection<UserRankingItem>();
            LoadLeaderboardCommand = new AsyncRelayCommand(LoadLeaderboardAsync, CanLoadLeaderboard);
            CloseCommand = new RelayCommand(ExecuteClose);
        }

        /// <summary>
        /// Occurs when the scoreboard requests to close.
        /// </summary>
        public event EventHandler CloseRequested;

        public ObservableCollection<UserRankingItem> Rankings { get; }

        public ObservableCollection<UserRankingItem> RemainingRankings { get; }

        public UserRankingItem FirstPlace
        {
            get => _firstPlace;
            private set => SetProperty(ref _firstPlace, value);
        }

        public UserRankingItem SecondPlace
        {
            get => _secondPlace;
            private set => SetProperty(ref _secondPlace, value);
        }

        public UserRankingItem ThirdPlace
        {
            get => _thirdPlace;
            private set => SetProperty(ref _thirdPlace, value);
        }

        public bool HasRankings => Rankings.Count > 0;

        public bool HasRemainingRankings => RemainingRankings.Count > 0;

        public bool IsEmpty => !IsBusy && Rankings.Count == 0;

        public int RankingsCount => Rankings.Count;

        public ICommand LoadLeaderboardCommand { get; }

        public ICommand CloseCommand { get; }

        /// <summary>
        /// Gets a value indicating whether the leaderboard request is currently running.
        /// </summary>
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                OnPropertyChanged(nameof(IsEmpty));
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                ReleaseRankingImages();
            }
        }

        private bool CanLoadLeaderboard()
        {
            return !_isDisposed && !IsBusy && _playerProfileClient != null;
        }

        private async Task LoadLeaderboardAsync()
        {
            if (CanLoadLeaderboard())
            {
                IsBusy = true;
                try
                {
                    PlayerProfileClientResult result =
                        await _playerProfileClient.GetExperienceLeaderboardAsync(DefaultLeaderboardLimit);
                    ApplyLeaderboardResult(result);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private void ApplyLeaderboardResult(PlayerProfileClientResult result)
        {
            if (!_isDisposed)
            {
                if (result != null && result.IsSuccessful && result.LeaderboardEntries != null)
                {
                    ReleaseRankingImages();
                    Rankings.Clear();
                    RemainingRankings.Clear();
                    foreach (PlayerLeaderboardEntry entry in result.LeaderboardEntries)
                    {
                        Rankings.Add(new UserRankingItem
                        {
                            ProfileImage = CreateRankingImage(entry.ProfileOwnerUserId),
                            Position = entry.Position,
                            Username = entry.Username,
                            TotalXP = entry.TotalXP,
                            Level = entry.Level
                        });
                    }

                    RefreshRankingSections();
                }
                else
                {
                    _dialogService?.ShowError(ResolveLeaderboardFailureCode(result));
                }
            }
        }

        private void RefreshRankingSections()
        {
            FirstPlace = Rankings.Count > 0 ? Rankings[0] : null;
            SecondPlace = Rankings.Count > 1 ? Rankings[1] : null;
            ThirdPlace = Rankings.Count > 2 ? Rankings[2] : null;

            RemainingRankings.Clear();
            for (int index = 3; index < Rankings.Count; index++)
            {
                RemainingRankings.Add(Rankings[index]);
            }

            OnPropertyChanged(nameof(HasRankings));
            OnPropertyChanged(nameof(HasRemainingRankings));
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(RankingsCount));
        }

        private static int ResolveLeaderboardFailureCode(PlayerProfileClientResult result)
        {
            int messageCode = MessageCode.LeaderboardLoadFailed;
            if (result != null)
            {
                switch (result.TransportErrorKind)
                {
                    case PlayerProfileTransportErrorKind.ConnectionTimeout:
                        messageCode = MessageCode.RequestTimeout;
                        break;
                    case PlayerProfileTransportErrorKind.ConnectionFailed:
                        messageCode = MessageCode.ConnectionFailed;
                        break;
                    case PlayerProfileTransportErrorKind.ClientConfigurationInvalid:
                        messageCode = MessageCode.ProfileClientConfigurationInvalid;
                        break;
                    default:
                        messageCode = MessageCode.LeaderboardLoadFailed;
                        break;
                }
            }

            return messageCode;
        }

        private void ReleaseRankingImages()
        {
            foreach (UserRankingItem ranking in Rankings)
            {
                ranking.ProfileImage?.Dispose();
            }
        }

        private ProfileImageViewModel CreateRankingImage(int profileOwnerUserId)
        {
            ProfileImageViewModel profileImage = null;
            if (profileOwnerUserId > 0 && _profileImageCache != null)
            {
                profileImage = new ProfileImageViewModel(profileOwnerUserId, _profileImageCache);
            }
            return profileImage;
        }

        private void ExecuteClose()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
