using System.Windows.Markup;

namespace View.Properties.Langs
{
    /// <summary>Exposes profile text without editing generated resource accessors.</summary>
    public static class PlayerProfileResources
    {
        private const string DefaultCultureTag = "es-MX";
        private const string ProfileUnavailableKey = "Profile_Label_Unavailable";
        private const string ProfileSaveChangesKey = "Profile_Button_SaveChanges";
        private const string ProfileCancelEditingKey = "Profile_Button_CancelEditing";
        private const string ProfileRetryLoadKey = "Profile_Button_RetryLoad";

        public static XmlLanguage InterfaceLanguage =>
            XmlLanguage.GetLanguage(Resources.Culture?.IetfLanguageTag ?? DefaultCultureTag);

        public static string Profile_Label_Unavailable =>
            Resources.ResourceManager.GetString(ProfileUnavailableKey, Resources.Culture);

        public static string Profile_Button_SaveChanges =>
            Resources.ResourceManager.GetString(ProfileSaveChangesKey, Resources.Culture);

        public static string Profile_Button_CancelEditing =>
            Resources.ResourceManager.GetString(ProfileCancelEditingKey, Resources.Culture);

        public static string Profile_Button_RetryLoad =>
            Resources.ResourceManager.GetString(ProfileRetryLoadKey, Resources.Culture);
    }
}
