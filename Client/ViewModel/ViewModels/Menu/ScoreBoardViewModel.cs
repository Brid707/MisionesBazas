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
            LoadLeaderboardCommand = new AsyncRelayCommand(LoadLeaderboardAsync, CanLoadLeaderboard);
            CloseCommand = new RelayCommand(ExecuteClose);
        }

        /// <summary>
        /// Occurs when the scoreboard requests to close.
        /// </summary>
        public event EventHandler CloseRequested;

        public ObservableCollection<UserRankingItem> Rankings { get; }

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
                }
                else
                {
                    _dialogService?.ShowError(ResolveLeaderboardFailureCode(result));
                }
            }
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
