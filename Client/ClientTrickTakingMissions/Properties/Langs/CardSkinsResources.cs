namespace View.Properties.Langs
{
    /// <summary>Exposes localized labels for the card skins dialog without editing generated accessors.</summary>
    public static class CardSkinsResources
    {
        public static string GameMenu_Button_CardSkins =>
            Resources.ResourceManager.GetString(nameof(GameMenu_Button_CardSkins), Resources.Culture);

        public static string CardSkins_Window_Title =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Window_Title), Resources.Culture);

        public static string CardSkins_Header_Title =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Header_Title), Resources.Culture);

        public static string CardSkins_Header_Subtitle =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Header_Subtitle), Resources.Culture);

        public static string CardSkins_Label_CurrentLevel =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_CurrentLevel), Resources.Culture);

        public static string CardSkins_Label_LevelFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_LevelFormat), Resources.Culture);

        public static string CardSkins_Label_ProgressFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_ProgressFormat), Resources.Culture);

        public static string CardSkins_Label_CollectionTitle =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_CollectionTitle), Resources.Culture);

        public static string CardSkins_Label_PreviewHeading =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewHeading), Resources.Culture);

        public static string CardSkins_Label_PreviewTitleFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewTitleFormat), Resources.Culture);

        public static string CardSkins_Label_PreviewHint =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewHint), Resources.Culture);

        public static string CardSkins_Label_PreviewNumber =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewNumber), Resources.Culture);

        public static string CardSkins_Label_PreviewAce =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewAce), Resources.Culture);

        public static string CardSkins_Label_PreviewKing =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewKing), Resources.Culture);

        public static string CardSkins_Label_PreviewBack =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_PreviewBack), Resources.Culture);

        public static string CardSkins_Label_RequiredLevelFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_RequiredLevelFormat), Resources.Culture);

        public static string CardSkins_Label_EquippedBadge =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_EquippedBadge), Resources.Culture);

        public static string CardSkins_Label_SelectedBadgeFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_SelectedBadgeFormat), Resources.Culture);

        public static string CardSkins_Label_UnlockedBadgeFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_UnlockedBadgeFormat), Resources.Culture);

        public static string CardSkins_Label_LockedBadgeFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_LockedBadgeFormat), Resources.Culture);

        public static string CardSkins_Label_HowToUnlockTitle =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_HowToUnlockTitle), Resources.Culture);

        public static string CardSkins_Label_HowToUnlockBody =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_HowToUnlockBody), Resources.Culture);

        public static string CardSkins_Label_SyncNote =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_SyncNote), Resources.Culture);

        public static string CardSkins_Label_UnavailableLevel =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_UnavailableLevel), Resources.Culture);

        public static string CardSkins_Label_Loading =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Label_Loading), Resources.Culture);

        public static string CardSkins_Button_EquipFormat =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Button_EquipFormat), Resources.Culture);

        public static string CardSkins_Button_AlreadyEquipped =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Button_AlreadyEquipped), Resources.Culture);

        public static string CardSkins_Name_Default =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Name_Default), Resources.Culture);

        public static string CardSkins_Name_Bronze =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Name_Bronze), Resources.Culture);

        public static string CardSkins_Name_Silver =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Name_Silver), Resources.Culture);

        public static string CardSkins_Name_Gold =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Name_Gold), Resources.Culture);

        public static string CardSkins_Name_Diamond =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Name_Diamond), Resources.Culture);

        public static string CardSkins_Description_Default =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Description_Default), Resources.Culture);

        public static string CardSkins_Description_Bronze =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Description_Bronze), Resources.Culture);

        public static string CardSkins_Description_Silver =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Description_Silver), Resources.Culture);

        public static string CardSkins_Description_Gold =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Description_Gold), Resources.Culture);

        public static string CardSkins_Description_Diamond =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Description_Diamond), Resources.Culture);

        public static string CardSkins_Status_EquippedSuccess =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Status_EquippedSuccess), Resources.Culture);

        public static string CardSkins_Notice_GuestUnavailable =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Notice_GuestUnavailable), Resources.Culture);

        public static string CardSkins_Error_LoadFailed =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_LoadFailed), Resources.Culture);

        public static string CardSkins_Error_LevelRequired =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_LevelRequired), Resources.Culture);

        public static string CardSkins_Error_MatchInProgress =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_MatchInProgress), Resources.Culture);

        public static string CardSkins_Error_InvalidSkin =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_InvalidSkin), Resources.Culture);

        public static string CardSkins_Error_AccessDenied =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_AccessDenied), Resources.Culture);

        public static string CardSkins_Error_SaveFailed =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_SaveFailed), Resources.Culture);

        public static string CardSkins_Error_SaveUnconfirmed =>
            Resources.ResourceManager.GetString(nameof(CardSkins_Error_SaveUnconfirmed), Resources.Culture);

        public static string GetString(string key)
        {
            return string.IsNullOrEmpty(key)
                ? string.Empty
                : Resources.ResourceManager.GetString(key, Resources.Culture) ?? key;
        }
    }
}
