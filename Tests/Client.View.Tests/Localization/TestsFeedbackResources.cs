using System.Globalization;
using Model.GameServices;
using NUnit.Framework;
using View.Converters;
using View.Properties.Langs;
using View.Services;
using ViewModel.Constants;

namespace Client.View.Tests.Localization
{
    [TestFixture]
    public sealed class TestsFeedbackResources
    {
        private const string AccountBannedKey = "Chat_Error_AccountBanned";

        [TestCase(ProfileImageFeedback.Uploading, "Profile_Status_ImageUploading")]
        [TestCase(ProfileImageFeedback.UploadSucceeded, "Profile_Message_ImageUploadSucceeded")]
        [TestCase(ProfileImageFeedback.AuthenticationRequired, "Profile_Error_ImageAuthenticationRequired")]
        [TestCase(ProfileImageFeedback.ImageServiceBusy, "Profile_Error_ImageServiceBusy")]
        [TestCase(ProfileImageFeedback.InvalidImageRequest, "Profile_Error_ImageOperationFailed")]
        [TestCase(ProfileImageFeedback.ImageSizeExceeded, "Profile_Error_ImageSizeExceeded")]
        [TestCase(ProfileImageFeedback.InvalidImageFormat, "Profile_Error_InvalidImageFormat")]
        [TestCase(ProfileImageFeedback.ImageDimensionsExceeded, "Profile_Error_ImageDimensionsExceeded")]
        [TestCase(ProfileImageFeedback.ImageNotFound, "Profile_Error_ImageOperationFailed")]
        [TestCase(ProfileImageFeedback.InvalidStoredImage, "Profile_Error_ImageOperationFailed")]
        [TestCase(ProfileImageFeedback.ImageStorageUnavailable, "Profile_Error_ImageStorageUnavailable")]
        [TestCase(ProfileImageFeedback.ImageConnectionUnavailable, "Profile_Error_ImageConnectionUnavailable")]
        [TestCase(ProfileImageFeedback.ImageFileUnavailable, "Profile_Error_ImageFileUnavailable")]
        [TestCase(ProfileImageFeedback.OperationFailed, "Profile_Error_ImageOperationFailed")]
        public void Convert_ProfileImageFeedback_ReturnsLocalizedText(ProfileImageFeedback feedback, string expectedKey)
        {
            var converter = new ProfileImageFeedbackToStringConverter();

            object text = converter.Convert(feedback, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.That(text, Is.Not.Empty.And.EqualTo(
                Resources.ResourceManager.GetString(expectedKey, Resources.Culture)));
        }

        [Test]
        public void FormatSubmissionFeedback_BannedAccount_ReturnsAccountBannedText()
        {
            var outcome = new LobbyChatMessageSubmissionOutcome
            {
                ChatMessageRejectionReason = ChatMessageRejectionReason.ChatAccountBanned
            };

            string text = ChatModerationTextFormatter.FormatSubmissionFeedback(outcome);

            Assert.That(text, Is.Not.Empty.And.EqualTo(
                Resources.ResourceManager.GetString(AccountBannedKey, CultureInfo.CurrentUICulture)));
        }

        [TestCase("Credential_Message_ChallengeIssued")]
        [TestCase("Credential_Message_CodeConfirmed")]
        [TestCase("Credential_Message_EmailVerified")]
        [TestCase("Credential_Message_PasswordUpdated")]
        [TestCase("Credential_Error_InvalidInput")]
        [TestCase("Credential_Error_InvalidCode")]
        [TestCase("Credential_Error_RetryLater")]
        [TestCase("Credential_Error_Unavailable")]
        [TestCase("Credential_Error_AccountUnavailable")]
        [TestCase("Credential_Error_NotAllowed")]
        [TestCase("Credential_Error_CodeExpired")]
        [TestCase("Credential_Error_CodeUnavailable")]
        [TestCase("Credential_Error_AttemptsExceeded")]
        [TestCase("Credential_Error_PasswordUpdateUnconfirmed")]
        [TestCase("Credential_Error_ConnectionFailed")]
        [TestCase("Credential_Error_ConnectionTimeout")]
        [TestCase("Credential_Error_ClientConfigurationInvalid")]
        [TestCase("Common_Error_MatchUnavailable")]
        public void GetString_KeyComposedAtRuntime_ReturnsText(string resourceKey)
        {
            string text = Resources.ResourceManager.GetString(resourceKey, CultureInfo.InvariantCulture);

            Assert.That(text, Is.Not.Null.And.Not.Empty);
        }
    }
}
