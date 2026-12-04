namespace View.Properties.Langs
{
    /// <summary>Provides localized deletion-dialog labels using the selected UI culture.</summary>
    public static class AccountDeletionResources
    {
        public static string AccountDeletion_Label_Title => Resources.ResourceManager.GetString(
            nameof(AccountDeletion_Label_Title), Resources.Culture);

        public static string AccountDeletion_Button_ReturnHome => Resources.ResourceManager.GetString(
            nameof(AccountDeletion_Button_ReturnHome), Resources.Culture);

        public static string AccountDeletion_Button_Confirm => Resources.ResourceManager.GetString(
            nameof(AccountDeletion_Button_Confirm), Resources.Culture);
    }
}
