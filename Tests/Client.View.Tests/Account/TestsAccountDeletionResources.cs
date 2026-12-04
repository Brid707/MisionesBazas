using System.Globalization;
using System.Reflection;
using System.Resources;

using NUnit.Framework;

namespace Client.View.Tests
{
    [TestFixture]
    public sealed class TestsAccountDeletionResources
    {
        [TestCase("es-MX")]
        [TestCase("en-US")]
        public void AccountDeletionResources_SupportedLanguage_HasEveryFeedback(string cultureName)
        {
            var resources = new ResourceManager("View.Properties.Langs.Resources", Assembly.Load("View"));
            string[] keys =
            {
                "AccountDeletion_Label_Title", "AccountDeletion_Button_Confirm", "AccountDeletion_Message_Warning",
                "AccountDeletion_Error_Unavailable", "AccountDeletion_Error_AuthenticationRequired",
                "AccountDeletion_Error_InvalidPassword", "AccountDeletion_Error_ActiveParticipation",
                "AccountDeletion_Error_InvalidRequest", "AccountDeletion_Error_ResultUnconfirmed",
                "AccountDeletion_Status_Deleted", "Profile_Error_AccountDeleted", "Common_Button_Cancel",
                "AccountDeletion_Button_ReturnHome"
            };
            bool hasEveryFeedback = true;

            foreach (string key in keys)
            {
                hasEveryFeedback &= !string.IsNullOrWhiteSpace(resources.GetString(key, new CultureInfo(cultureName)));
            }

            Assert.That(hasEveryFeedback, Is.True);
        }
    }
}
