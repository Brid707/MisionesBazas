using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.Services;
using Model.Session;
using ViewModel.Base;
using ViewModel.Constants;

namespace ViewModel.ViewModels
{
    /// <summary>Shows the card skins that the account has unlocked and equips the selected one.</summary>
    public sealed class CardSkinsViewModel : ViewModelBase, IDisposable
    {
        private const string EquippedSuccessKey = "CardSkins_Status_EquippedSuccess";
        private const string GuestUnavailableKey = "CardSkins_Notice_GuestUnavailable";
        private const string LoadFailedKey = "CardSkins_Error_LoadFailed";
        private const string SaveFailedKey = "CardSkins_Error_SaveFailed";
        private const string SaveUnconfirmedKey = "CardSkins_Error_SaveUnconfirmed";

        private static readonly Dictionary<PlayerProfileFailureReason, string> SaveFailureKeys =
            new Dictionary<PlayerProfileFailureReason, string>
            {
                { PlayerProfileFailureReason.CardSkinLocked, "CardSkins_Error_LevelRequired" },
                { PlayerProfileFailureReason.MatchInProgress, "CardSkins_Error_MatchInProgress" },
                { PlayerProfileFailureReason.InvalidCardSkin, "CardSkins_Error_InvalidSkin" },
                { PlayerProfileFailureReason.AccessDenied, "CardSkins_Error_AccessDenied" }
            };

        private readonly IPlayerProfileClient _playerProfileClient;
        private readonly IUserSession _userSession;
        private CardSkinItemViewModel _selectedSkin;
        private int? _currentLevel;
        private string _feedbackResourceKey = string.Empty;
        private bool _isErrorFeedback;
        private bool _isLoading;
        private bool _hasLoadedSkins;
        private bool _isDisposed;

        public CardSkinsViewModel(IPlayerProfileClient playerProfileClient, IUserSession userSession)
        {
            _playerProfileClient = playerProfileClient;
            _userSession = userSession;
            Skins = Enum.GetValues(typeof(CardSkin)).Cast<CardSkin>()
                .Select(skin => new CardSkinItemViewModel(skin, SelectSkin)).ToArray();
            LoadSkinsCommand = new AsyncRelayCommand(LoadSkinsAsync);
            EquipSelectedSkinCommand = new AsyncRelayCommand(EquipSelectedSkinAsync, CanEquipSelectedSkin);
            CloseCommand = new RelayCommand(ExecuteClose);
            SelectSkin(FindSkin(CardSkin.Default));
        }

        public event EventHandler CloseRequested;

        public IReadOnlyList<CardSkinItemViewModel> Skins { get; }

        public ICommand LoadSkinsCommand { get; }

        public ICommand EquipSelectedSkinCommand { get; }

        public ICommand CloseCommand { get; }

        public CardSkinItemViewModel SelectedSkin
        {
            get => _selectedSkin;
            private set => SetProperty(ref _selectedSkin, value);
        }

        public bool IsSelectedSkinEquipped => SelectedSkin.IsEquipped;

        public bool IsSelectedSkinLocked => SelectedSkin.IsLocked;

        public int? CurrentLevel
        {
            get => _currentLevel;
            private set => SetProperty(ref _currentLevel, value);
        }

        public int UnlockedCount => Skins.Count(skin => !skin.IsLocked);

        public int TotalSkinCount => Skins.Count;

        public double UnlockProgressRatio => (double)UnlockedCount / TotalSkinCount;

        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set
            {
                if (IsPropertyUpdated(ref _feedbackResourceKey, value))
                {
                    OnPropertyChanged(nameof(HasFeedback));
                }
            }
        }

        public bool HasFeedback => !string.IsNullOrEmpty(FeedbackResourceKey);

        public bool IsErrorFeedback
        {
            get => _isErrorFeedback;
            private set => SetProperty(ref _isErrorFeedback, value);
        }

        public void Dispose()
        {
            _isDisposed = true;
        }

        private async Task LoadSkinsAsync()
        {
            UserSessionData currentUser = _userSession.CurrentUser;
            if (string.IsNullOrEmpty(currentUser?.AccountSessionToken))
            {
                ShowGuestCollection();
            }
            else
            {
                IsLoading = true;
                try
                {
                    ApplyLoadResult(await _playerProfileClient.GetOwnProfileAsync(currentUser.AccountSessionToken));
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        private void ShowGuestCollection()
        {
            CardSkinItemViewModel defaultSkin = FindSkin(CardSkin.Default);
            defaultSkin.IsLocked = false;
            MarkEquippedSkin(defaultSkin);
            ShowFeedback(GuestUnavailableKey, false);
        }

        private void ApplyLoadResult(PlayerProfileClientResult result)
        {
            if (!_isDisposed)
            {
                if (result?.Profile?.CardSkins == null)
                {
                    ShowFeedback(LoadFailedKey, true);
                }
                else
                {
                    ApplyLoadedProfile(result.Profile);
                }
            }
        }

        private void ApplyLoadedProfile(PlayerProfileDetails profile)
        {
            _hasLoadedSkins = true;
            CurrentLevel = profile.Level;
            foreach (CardSkinItemViewModel skin in Skins)
            {
                byte cardSkinId = CardSkinMapper.MapToIdentifier(skin.Skin);
                skin.RequiredLevel = profile.CardSkins
                    .FirstOrDefault(unlock => unlock.CardSkinId == cardSkinId)?.RequiredLevel;
                bool isUnlocked = skin.RequiredLevel <= profile.Level;
                skin.IsLocked = !isUnlocked;
            }

            CardSkinItemViewModel equippedSkin = FindSkin(
                CardSkinMapper.MapFromIdentifier(profile.EquippedCardSkinId));
            MarkEquippedSkin(equippedSkin);
            SelectSkin(equippedSkin);
        }

        private bool CanEquipSelectedSkin()
        {
            return !_isDisposed && _hasLoadedSkins && !IsSelectedSkinLocked && !IsSelectedSkinEquipped;
        }

        private async Task EquipSelectedSkinAsync()
        {
            CardSkinItemViewModel requestedSkin = SelectedSkin;
            ClearFeedback();
            PlayerProfileClientResult result = await _playerProfileClient.ChangeOwnCardSkinAsync(new CardSkinChange
            {
                AccountSessionToken = _userSession.CurrentUser?.AccountSessionToken,
                CardSkinId = CardSkinMapper.MapToIdentifier(requestedSkin.Skin)
            });
            if (!_isDisposed)
            {
                ApplyEquipResult(result, requestedSkin);
            }
        }

        private void ApplyEquipResult(PlayerProfileClientResult result, CardSkinItemViewModel requestedSkin)
        {
            if (result?.SavedCardSkinId == CardSkinMapper.MapToIdentifier(requestedSkin.Skin))
            {
                MarkEquippedSkin(requestedSkin);
                ShowFeedback(EquippedSuccessKey, false);
            }
            else
            {
                ShowFeedback(ResolveSaveFailureKey(result), true);
            }
        }

        private static string ResolveSaveFailureKey(PlayerProfileClientResult result)
        {
            string failureKey = SaveFailedKey;
            if (result != null && result.IsSaveUnconfirmed)
            {
                failureKey = SaveUnconfirmedKey;
            }
            else if (result?.FailureReason != null &&
                SaveFailureKeys.TryGetValue(result.FailureReason.Value, out string reasonKey))
            {
                failureKey = reasonKey;
            }

            return failureKey;
        }

        private void SelectSkin(CardSkinItemViewModel selectedSkin)
        {
            foreach (CardSkinItemViewModel skin in Skins)
            {
                skin.IsSelected = skin == selectedSkin;
            }

            SelectedSkin = selectedSkin;
            if (_hasLoadedSkins)
            {
                ClearFeedback();
            }

            RefreshCollectionState();
        }

        private void MarkEquippedSkin(CardSkinItemViewModel equippedSkin)
        {
            foreach (CardSkinItemViewModel skin in Skins)
            {
                skin.IsEquipped = skin == equippedSkin;
            }

            RefreshCollectionState();
        }

        private void RefreshCollectionState()
        {
            OnPropertyChanged(nameof(IsSelectedSkinEquipped));
            OnPropertyChanged(nameof(IsSelectedSkinLocked));
            OnPropertyChanged(nameof(UnlockedCount));
            OnPropertyChanged(nameof(UnlockProgressRatio));
            NotifyAllCommandsCanExecuteChanged();
        }

        private CardSkinItemViewModel FindSkin(CardSkin cardSkin)
        {
            return Skins.First(skin => skin.Skin == cardSkin);
        }

        private void ShowFeedback(string resourceKey, bool isError)
        {
            IsErrorFeedback = isError;
            FeedbackResourceKey = resourceKey;
        }

        private void ClearFeedback()
        {
            ShowFeedback(string.Empty, false);
        }

        private void ExecuteClose()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
