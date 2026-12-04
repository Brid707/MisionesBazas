using System.Globalization;
using System.Windows.Data;

using NUnit.Framework;
using View.Converters;
using ViewModel.Constants;
using Resources = View.Properties.Langs.Resources;

namespace Client.View.Tests.Converters
{
    [TestFixture]
    public sealed class TestsFeedbackConverters
    {
        private const string SpanishCultureCode = "es-MX";
        private const string EnglishCultureCode = "en-US";
        private const string MatchConnectingKey = "Match_Status_Connecting";
        private const string ProfileBiographyKey = "Profile_Label_Biography";
        private const string ProfileImageResourcePrefix = "Profile_Image_";
        private const string UnknownResourceKey = "NonExistent_Resource_Key_16";
        private const int NonStringInput = 42;
        private const int UndefinedImageFeedbackValue = 999;

        private CultureInfo _originalResourceCulture;

        [SetUp]
        public void SetUp()
        {
            _originalResourceCulture = Resources.Culture;
            Resources.Culture = CultureInfo.GetCultureInfo(SpanishCultureCode);
        }

        [TearDown]
        public void TearDown()
        {
            Resources.Culture = _originalResourceCulture;
        }

        [Test]
        public void MatchFeedbackConvert_KnownKey_ReturnsLocalizedResourceString()
        {
            MatchFeedbackKeyToStringConverter converter = new MatchFeedbackKeyToStringConverter();
            string expected = Resources.ResourceManager.GetString(MatchConnectingKey, Resources.Culture);

            object result = converter.Convert(MatchConnectingKey, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result is string resolved && !string.IsNullOrEmpty(resolved) && resolved == expected, Is.True);
        }

        [TestCase(null)]
        [TestCase(NonStringInput)]
        public void MatchFeedbackConvert_NullOrNonString_FallsBackToDefaultConnectingMessage(object input)
        {
            MatchFeedbackKeyToStringConverter converter = new MatchFeedbackKeyToStringConverter();
            string expected = Resources.ResourceManager.GetString(MatchConnectingKey, Resources.Culture);

            object result = converter.Convert(input, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void MatchFeedbackConvert_UnknownKey_ReturnsEmptyString()
        {
            MatchFeedbackKeyToStringConverter converter = new MatchFeedbackKeyToStringConverter();

            object result = converter.Convert(UnknownResourceKey, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(string.Empty));
        }

        [Test]
        public void MatchFeedbackConvert_EnglishCultureSelected_ReturnsEnglishTranslation()
        {
            Resources.Culture = CultureInfo.GetCultureInfo(EnglishCultureCode);
            MatchFeedbackKeyToStringConverter converter = new MatchFeedbackKeyToStringConverter();
            string expectedEnglish = Resources.ResourceManager.GetString(MatchConnectingKey, Resources.Culture);
            string spanishText = Resources.ResourceManager.GetString(MatchConnectingKey,
                CultureInfo.GetCultureInfo(SpanishCultureCode));

            object result = converter.Convert(MatchConnectingKey, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result is string resolved && resolved == expectedEnglish && resolved != spanishText, Is.True);
        }

        [Test]
        public void MatchFeedbackConvertBack_AnyValue_ReturnsDoNothing()
        {
            MatchFeedbackKeyToStringConverter converter = new MatchFeedbackKeyToStringConverter();

            object result = converter.ConvertBack(MatchConnectingKey, typeof(string), null,
                CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }

        [Test]
        public void ProfileFeedbackConvert_KnownKey_ReturnsLocalizedResourceString()
        {
            ProfileFeedbackKeyToStringConverter converter = new ProfileFeedbackKeyToStringConverter();
            string expected = Resources.ResourceManager.GetString(ProfileBiographyKey, Resources.Culture);

            object result = converter.Convert(ProfileBiographyKey, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result is string resolved && !string.IsNullOrEmpty(resolved) && resolved == expected, Is.True);
        }

        [TestCase(null)]
        [TestCase(NonStringInput)]
        [TestCase(UnknownResourceKey)]
        public void ProfileFeedbackConvert_NullNonStringOrUnknownKey_ReturnsEmptyString(object input)
        {
            ProfileFeedbackKeyToStringConverter converter = new ProfileFeedbackKeyToStringConverter();

            object result = converter.Convert(input, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(string.Empty));
        }

        [Test]
        public void ProfileFeedbackConvert_EnglishCultureSelected_UsesSelectedCulture()
        {
            Resources.Culture = CultureInfo.GetCultureInfo(EnglishCultureCode);
            ProfileFeedbackKeyToStringConverter converter = new ProfileFeedbackKeyToStringConverter();
            string expected = Resources.ResourceManager.GetString(ProfileBiographyKey, Resources.Culture);

            object result = converter.Convert(ProfileBiographyKey, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void ProfileFeedbackConvertBack_AnyValue_ReturnsDoNothing()
        {
            ProfileFeedbackKeyToStringConverter converter = new ProfileFeedbackKeyToStringConverter();

            object result = converter.ConvertBack(ProfileBiographyKey, typeof(string), null,
                CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }

        [TestCase(ProfileImageFeedback.Uploading)]
        [TestCase(ProfileImageFeedback.UploadSucceeded)]
        [TestCase(ProfileImageFeedback.ImageSizeExceeded)]
        public void ProfileImageFeedbackConvert_KnownEnumValue_ReturnsLocalizedResourceString(
            ProfileImageFeedback feedback)
        {
            ProfileImageFeedbackToStringConverter converter = new ProfileImageFeedbackToStringConverter();
            string expected = Resources.ResourceManager.GetString(ProfileImageResourcePrefix + feedback,
                Resources.Culture);

            object result = converter.Convert(feedback, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result is string resolved && !string.IsNullOrEmpty(resolved) && resolved == expected, Is.True);
        }

        [TestCase(ProfileImageFeedback.None)]
        [TestCase(null)]
        [TestCase(NonStringInput)]
        public void ProfileImageFeedbackConvert_NoneOrNonEnum_ReturnsEmptyString(object input)
        {
            ProfileImageFeedbackToStringConverter converter = new ProfileImageFeedbackToStringConverter();

            object result = converter.Convert(input, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(string.Empty));
        }

        [Test]
        public void ProfileImageFeedbackConvert_UndefinedEnumValue_FallsBackToOperationFailed()
        {
            ProfileImageFeedbackToStringConverter converter = new ProfileImageFeedbackToStringConverter();
            ProfileImageFeedback undefinedFeedback = (ProfileImageFeedback)UndefinedImageFeedbackValue;

            object result = converter.Convert(undefinedFeedback, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Resources.Profile_Image_OperationFailed));
        }

        [Test]
        public void ProfileImageFeedbackConvertBack_AnyValue_ReturnsDoNothing()
        {
            ProfileImageFeedbackToStringConverter converter = new ProfileImageFeedbackToStringConverter();

            object result = converter.ConvertBack(ProfileBiographyKey, typeof(ProfileImageFeedback), null,
                CultureInfo.InvariantCulture);

            Assert.That(result, Is.EqualTo(Binding.DoNothing));
        }
    }
}
