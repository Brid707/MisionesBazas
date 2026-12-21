namespace View.Properties.Langs
{
    /// <summary>Exposes localized startup guidance without modifying generated resource accessors.</summary>
    internal static class ClientStartupResources
    {
        internal static string ClientStartup_Window_Title => Resources.ResourceManager.GetString(
            nameof(ClientStartup_Window_Title), Resources.Culture);

        internal static string ClientStartup_Error_Configuration => Resources.ResourceManager.GetString(
            nameof(ClientStartup_Error_Configuration), Resources.Culture);

        internal static string ClientStartup_Error_Storage => Resources.ResourceManager.GetString(
            nameof(ClientStartup_Error_Storage), Resources.Culture);

        internal static string ClientStartup_Error_Security => Resources.ResourceManager.GetString(
            nameof(ClientStartup_Error_Security), Resources.Culture);

        internal static string ClientStartup_Error_Connection => Resources.ResourceManager.GetString(
            nameof(ClientStartup_Error_Connection), Resources.Culture);

        internal static string ClientStartup_Error_Resources => Resources.ResourceManager.GetString(
            nameof(ClientStartup_Error_Resources), Resources.Culture);
    }
}
