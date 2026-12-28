using System;
using System.Collections.Generic;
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
        private const string ProfileErrorResourcePrefix = "Profile_Error_";

        private static readonly IReadOnlyDictionary<ProfileImageFeedback, string> SpecificResourceKeys =
            new Dictionary<ProfileImageFeedback, string>
            {
                [ProfileImageFeedback.Uploading] = "Profile_Status_ImageUploading",
                [ProfileImageFeedback.UploadSucceeded] = "Profile_Message_ImageUploadSucceeded",
                [ProfileImageFeedback.AuthenticationRequired] = "Profile_Error_ImageAuthenticationRequired",
                [ProfileImageFeedback.OperationFailed] = "Profile_Error_ImageOperationFailed"
            };

        // Exception to Rule 2.2.2: Method signature imposed by external WPF interface (IValueConverter).
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string feedback = string.Empty;
            if (value is ProfileImageFeedback profileImageFeedback && profileImageFeedback != ProfileImageFeedback.None)
            {
                string resourceKey = SpecificResourceKeys.TryGetValue(profileImageFeedback, out string specificKey)
                    ? specificKey
                    : ProfileErrorResourcePrefix + profileImageFeedback;
                feedback = Properties.Langs.Resources.ResourceManager.GetString(resourceKey,
                    Properties.Langs.Resources.Culture) ??
                    Properties.Langs.Resources.Profile_Error_ImageOperationFailed;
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
