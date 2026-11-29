using System;
using System.Globalization;
using System.Windows.Data;
using ViewModel.Constants;

namespace View.Converters
{
    /// <summary>
    /// Maps image operation codes to localized presentation text.
    /// </summary>
    public sealed class ProfileImageFeedbackToStringConverter : IValueConverter
    {
        private const string ProfileImageResourcePrefix = "Profile_Image_";

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string feedback = string.Empty;
            if (value is ProfileImageFeedback profileImageFeedback && profileImageFeedback != ProfileImageFeedback.None)
            {
                string resourceKey = ProfileImageResourcePrefix + profileImageFeedback;
                feedback = Properties.Langs.Resources.ResourceManager.GetString(resourceKey,
                    Properties.Langs.Resources.Culture) ?? Properties.Langs.Resources.Profile_Image_OperationFailed;
            }
            return feedback;
        }

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
