using System;
using System.Globalization;
using System.Windows.Data;

namespace View.Converters
{
    /// <summary>Resolves match feedback resource keys in the selected interface language.</summary>
    public sealed class MatchFeedbackKeyToStringConverter : IValueConverter
    {
        private const string DefaultMatchFeedbackKey = "Match_Connecting";

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string resourceKey = value as string ?? DefaultMatchFeedbackKey;
            return Properties.Langs.Resources.ResourceManager.GetString(resourceKey,
                Properties.Langs.Resources.Culture) ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
