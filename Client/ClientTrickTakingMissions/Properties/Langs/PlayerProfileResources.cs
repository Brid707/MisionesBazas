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
        private const string ProfileWindowTitleKey = "Profile_Window_Title";
        private const string ProfileClosePublicProfileKey = "Profile_Button_ClosePublicProfile";
        private const string ProfileViewPublicProfileKey = "Profile_Button_ViewPublicProfile";
        private const string ProfilePublicReadOnlyKey = "Profile_Message_PublicReadOnly";
        private const string ProfileGuestHasNoPublicProfileKey = "Profile_Message_GuestHasNoPublicProfile";
        private const string ScoreBoardLevelKey = "ScoreBoard_Label_Level";
        private const string ProfileLevelKey = "Profile_Label_Level";
        private const string ProfileExperienceKey = "Profile_Label_Experience";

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

        public static string Profile_Window_Title =>
            Resources.ResourceManager.GetString(ProfileWindowTitleKey, Resources.Culture);

        public static string Profile_Button_ClosePublicProfile =>
            Resources.ResourceManager.GetString(ProfileClosePublicProfileKey, Resources.Culture);

        public static string Profile_Button_ViewPublicProfile =>
            Resources.ResourceManager.GetString(ProfileViewPublicProfileKey, Resources.Culture);

        public static string Profile_Message_PublicReadOnly =>
            Resources.ResourceManager.GetString(ProfilePublicReadOnlyKey, Resources.Culture);

        public static string Profile_Message_GuestHasNoPublicProfile =>
            Resources.ResourceManager.GetString(ProfileGuestHasNoPublicProfileKey, Resources.Culture);

        public static string ScoreBoard_Label_Level =>
            Resources.ResourceManager.GetString(ScoreBoardLevelKey, Resources.Culture);

        public static string Profile_Label_Level =>
            Resources.ResourceManager.GetString(ProfileLevelKey, Resources.Culture);

        public static string Profile_Label_Experience =>
            Resources.ResourceManager.GetString(ProfileExperienceKey, Resources.Culture);
    }
}
