using System;
using System.Windows.Input;
using ViewModel.Base;
using ViewModel.Constants;

namespace ViewModel.ViewModels
{
    /// <summary>Represents one card skin of the collection and its state for the current account.</summary>
    public sealed class CardSkinItemViewModel : ViewModelBase
    {
        private const string DisplayNameKeyPrefix = "CardSkins_Name_";
        private const string DescriptionKeyPrefix = "CardSkins_Description_";

        private int? _requiredLevel;
        private bool _isLocked = true;
        private bool _isEquipped;
        private bool _isSelected;

        public CardSkinItemViewModel(CardSkin skin, Action<CardSkinItemViewModel> selectSkin)
        {
            Skin = skin;
            DisplayNameKey = DisplayNameKeyPrefix + skin;
            DescriptionKey = DescriptionKeyPrefix + skin;
            SelectCommand = new RelayCommand(() => selectSkin(this));
        }

        public CardSkin Skin { get; }

        public string DisplayNameKey { get; }

        public string DescriptionKey { get; }

        public ICommand SelectCommand { get; }

        public int? RequiredLevel
        {
            get => _requiredLevel;
            internal set => SetProperty(ref _requiredLevel, value);
        }

        public bool IsLocked
        {
            get => _isLocked;
            internal set => SetProperty(ref _isLocked, value);
        }

        public bool IsEquipped
        {
            get => _isEquipped;
            internal set => SetProperty(ref _isEquipped, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            internal set => SetProperty(ref _isSelected, value);
        }
    }
}
