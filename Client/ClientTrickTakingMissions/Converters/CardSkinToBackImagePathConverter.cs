using System;
using System.Globalization;
using System.Windows.Data;
using ViewModel.Constants;

namespace View.Converters
{
    /// <summary>Resolves the packaged card back that belongs to a player's card skin.</summary>
    public sealed class CardSkinToBackImagePathConverter : IValueConverter
    {
        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            CardSkin cardSkin = value is CardSkin equippedCardSkin ? equippedCardSkin : CardSkin.Default;
            return CardArtworkPathResolver.ResolveCardBackPath(cardSkin);
        }

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
