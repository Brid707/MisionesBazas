using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;
using NUnit.Framework;
using View.Properties.Langs;

namespace Client.View.Tests.Localization
{
    [TestFixture]
    public sealed class TestsResourceParity
    {
        private const string SpanishCultureName = "es-MX";
        private const string EnglishCultureName = "en-US";
        private const string GameInformationKey = "FriendsBar_Label_GameInformation";
        private const string ConnectionLostKey = "Lobby_Error_ConnectionLost";
        private const string ConnectionLostReturnedToMenuKey = "Lobby_Error_ConnectionLostReturnedToMenu";
        private const char KeySeparator = '_';
        private const int KeySegmentCount = 3;

        [TestCase(SpanishCultureName)]
        [TestCase(EnglishCultureName)]
        public void ResourceKeys_MandatoryCulture_MatchNeutralKeys(string cultureName)
        {
            Dictionary<string, string> neutralTexts = ReadTexts(CultureInfo.InvariantCulture);

            Dictionary<string, string> cultureTexts = ReadTexts(CultureInfo.GetCultureInfo(cultureName));

            Assert.That(cultureTexts.Keys, Is.EquivalentTo(neutralTexts.Keys));
        }

        [Test]
        public void NeutralTexts_SpanishBaseLanguage_MatchSpanishTexts()
        {
            Dictionary<string, string> spanishTexts = ReadTexts(CultureInfo.GetCultureInfo(SpanishCultureName));

            Dictionary<string, string> neutralTexts = ReadTexts(CultureInfo.InvariantCulture);

            Assert.That(neutralTexts, Is.EquivalentTo(spanishTexts));
        }

        [Test]
        public void ResourceKeys_NeutralCulture_FollowModuleCategoryDescriptorFormat()
        {
            Dictionary<string, string> neutralTexts = ReadTexts(CultureInfo.InvariantCulture);

            IEnumerable<string> invalidKeys = neutralTexts.Keys.Where(
                key => key.Split(KeySeparator).Length != KeySegmentCount);

            Assert.That(invalidKeys, Is.Empty);
        }

        [TestCase(SpanishCultureName, "Misiones: 5 Jugadores 3/4")]
        [TestCase(EnglishCultureName, "Missions: 5 Players 3/4")]
        public void GameInformation_FormattedValues_ReplacesEveryPlaceholder(string cultureName, string expectedText)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);
            string template = Resources.ResourceManager.GetString(GameInformationKey, culture);

            string text = string.Format(culture, template, 5, 3, 4);

            Assert.That(text, Is.EqualTo(expectedText));
        }

        [TestCase(SpanishCultureName)]
        [TestCase(EnglishCultureName)]
        public void ConnectionLostTexts_LobbyAndReturnToMenu_AreDifferent(string cultureName)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

            string lobbyText = Resources.ResourceManager.GetString(ConnectionLostKey, culture);
            string returnText = Resources.ResourceManager.GetString(ConnectionLostReturnedToMenuKey, culture);

            Assert.That(returnText, Is.Not.Null.And.Not.EqualTo(lobbyText));
        }

        private static Dictionary<string, string> ReadTexts(CultureInfo culture)
        {
            ResourceSet resourceSet = Resources.ResourceManager.GetResourceSet(culture, true, false);

            return resourceSet.Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key,
                entry => (string)entry.Value);
        }
    }
}
