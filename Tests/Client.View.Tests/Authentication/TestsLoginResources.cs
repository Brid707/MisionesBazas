using System.Globalization;
using NUnit.Framework;
using View.Properties.Langs;

namespace Client.View.Tests.Authentication
{
    [TestFixture]
    public sealed class TestsLoginResources
    {
        [TestCase("es-MX", "La respuesta del servidor")]
        [TestCase("en-US", "The server response")]
        public void LoginResponseFeedback_SelectedCulture_UsesLocalizedGuidance(string cultureName,
            string expectedStart)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

            string message = Resources.ResourceManager.GetString("Credential_Error_LoginResponseInvalid", culture);

            Assert.That(message, Does.StartWith(expectedStart));
        }
    }
}
