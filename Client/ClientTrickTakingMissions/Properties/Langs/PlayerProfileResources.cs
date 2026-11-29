using System.Windows.Markup;

namespace View.Properties.Langs
{
    /// <summary>Exposes profile text without editing generated resource accessors.</summary>
    public static class PlayerProfileResources
    {
        private const string DefaultCultureTag = "es-MX";
        private const string ProfileUnavailableKey = "Profile_Unavailable";
        private const string ProfileSaveChangesKey = "Profile_SaveChanges";
        private const string ProfileCancelEditingKey = "Profile_CancelEditing";
        private const string ProfileRetryLoadKey = "Profile_RetryLoad";

        public static XmlLanguage InterfaceLanguage =>
            XmlLanguage.GetLanguage(Resources.Culture?.IetfLanguageTag ?? DefaultCultureTag);

        public static string Profile_Unavailable =>
            Resources.ResourceManager.GetString(ProfileUnavailableKey, Resources.Culture);

        public static string Profile_SaveChanges =>
            Resources.ResourceManager.GetString(ProfileSaveChangesKey, Resources.Culture);

        public static string Profile_CancelEditing =>
            Resources.ResourceManager.GetString(ProfileCancelEditingKey, Resources.Culture);

        public static string Profile_RetryLoad =>
            Resources.ResourceManager.GetString(ProfileRetryLoadKey, Resources.Culture);
    }
}
