using System;
using System.Windows;
using View.Views;

namespace Client.View.Tests
{
    /// <summary>Loads the packaged client themes into the application shared by the view tests.</summary>
    internal static class ApplicationThemes
    {
        private const string ThemeAddressFormat = "/{0};component/Themes/{1}.xaml";

        private static readonly string[] ThemeNames =
        {
            "Colors", "DialogStyles", "ProfileImages", "PlayerProfileStyles", "AccountCredentialStyles", "GameBranding"
        };

        internal static void Load()
        {
            Application application = Application.Current ?? new Application();
            string assemblyName = typeof(GameMatchPage).Assembly.GetName().Name;
            foreach (string themeName in ThemeNames)
            {
                var themeAddress = new Uri(string.Format(ThemeAddressFormat, assemblyName, themeName),
                    UriKind.Relative);
                application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = themeAddress });
            }
        }
    }
}
