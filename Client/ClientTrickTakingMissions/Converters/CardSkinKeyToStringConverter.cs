using System;
using System.Globalization;
using System.Windows.Data;
using View.Properties.Langs;

namespace View.Converters
{
    /// <summary>Resolves card skin resource keys and formats single-value or composite localized labels.</summary>
    public sealed class CardSkinKeyToStringConverter : IValueConverter, IMultiValueConverter
    {
        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string formatKey = parameter as string;
            string localizedText = CardSkinsResources.GetString(value as string);
            if (!string.IsNullOrEmpty(formatKey))
            {
                object localizedValue = ResolveText(value);
                localizedText = localizedValue == null
                    ? CardSkinsResources.CardSkins_Label_UnavailableLevel
                    : string.Format(culture, CardSkinsResources.GetString(formatKey), localizedValue);
            }

            return localizedText;
        }

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IMultiValueConverter).
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            string formatKey = parameter as string;
            string localizedText = string.Empty;
            if (values != null && values.Length > 0 && !string.IsNullOrEmpty(formatKey))
            {
                object[] localizedValues = Array.ConvertAll(values, ResolveText);
                localizedText = string.Format(culture, CardSkinsResources.GetString(formatKey), localizedValues);
            }

            return localizedText;
        }

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IMultiValueConverter).
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return null;
        }

        private static object ResolveText(object value)
        {
            return value is string resourceKey ? CardSkinsResources.GetString(resourceKey) : value;
        }
    }
}
