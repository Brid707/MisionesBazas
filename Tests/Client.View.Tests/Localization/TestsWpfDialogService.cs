using System.Globalization;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using View.Properties.Langs;
using View.Services;
using View.Views;
using ViewModel.Constants;

namespace Client.View.Tests.Localization
{
    [TestFixture]
    public sealed class TestsWpfDialogService
    {
        private const string SpanishCultureName = "es-MX";

        private CultureInfo _previousCulture;
        private RecordingGameNoticePresenter _presenter;
        private WpfDialogService _dialogService;

        [SetUp]
        public void SetUp()
        {
            _previousCulture = Resources.Culture;
            Resources.Culture = CultureInfo.GetCultureInfo(SpanishCultureName);
            _presenter = new RecordingGameNoticePresenter();
            _dialogService = new WpfDialogService(NullLoggerService.Instance, _presenter);
        }

        [TearDown]
        public void TearDown()
        {
            Resources.Culture = _previousCulture;
        }

        [TestCase(MessageCode.PasswordChangeDialogUnavailable, GameNoticeKind.Error)]
        [TestCase(MessageCode.PasswordChangeSignInUnavailable, GameNoticeKind.Error)]
        [TestCase(MessageCode.ConnectionFailed, GameNoticeKind.Error)]
        [TestCase(MessageCode.LeaderboardLoadFailed, GameNoticeKind.Error)]
        [TestCase(MessageCode.LoginResponseInvalid, GameNoticeKind.Error)]
        [TestCase(MessageCode.FriendUserNotFound, GameNoticeKind.Warning)]
        [TestCase(MessageCode.LobbyDisbanded, GameNoticeKind.Warning)]
        [TestCase(MessageCode.LobbyStartFailed, GameNoticeKind.Warning)]
        [TestCase(MessageCode.FriendRequestDuplicate, GameNoticeKind.Warning)]
        [TestCase(MessageCode.FriendPlayerBlocked, GameNoticeKind.Blocked)]
        [TestCase(MessageCode.ProfileAccessDenied, GameNoticeKind.Blocked)]
        [TestCase(MessageCode.ProfileAccountDeleted, GameNoticeKind.Blocked)]
        [TestCase(MessageCode.AccountDeleted, GameNoticeKind.Information)]
        [TestCase(MessageCode.FriendInvitationSent, GameNoticeKind.Information)]
        public void ShowWarning_MappedMessageCode_SelectsExpectedNoticeKind(int messageCode,
            GameNoticeKind expectedKind)
        {
            _dialogService.ShowWarning(messageCode);

            Assert.That(_presenter.LastOptions.NoticeKind, Is.EqualTo(expectedKind));
        }

        [Test]
        public void ShowWarning_FriendUserNotFound_UsesUserNotFoundTitle()
        {
            _dialogService.ShowWarning(MessageCode.FriendUserNotFound);

            Assert.That(_presenter.LastOptions.Title, Is.EqualTo(DialogResources.Dialog_Title_UserNotFound));
        }

        [TestCase(MessageCode.MatchConfirmExit)]
        [TestCase(MessageCode.LobbyConfirmKickPlayer)]
        [TestCase(MessageCode.FriendConfirmDelete)]
        public void IsConfirmationAccepted_ConfirmationCode_UsesConfirmationNoticeKind(int messageCode)
        {
            _presenter.IsNextNoticeAccepted = true;

            bool isAccepted = _dialogService.IsConfirmationAccepted(messageCode);

            Assert.That(isAccepted && _presenter.LastOptions.NoticeKind == GameNoticeKind.Confirmation, Is.True);
        }

        [TestCase(MessageCode.LobbyDisbanded)]
        [TestCase(MessageCode.LobbyStartFailed)]
        [TestCase(MessageCode.LobbyConfirmKickPlayer)]
        [TestCase(MessageCode.FriendConfirmDelete)]
        [TestCase(MessageCode.FriendInvitationSent)]
        [TestCase(MessageCode.FriendRequestDuplicate)]
        [TestCase(MessageCode.FriendPlayerBlocked)]
        [TestCase(MessageCode.FriendInvalidState)]
        [TestCase(MessageCode.FriendValidationFailed)]
        [TestCase(MessageCode.FriendSessionRequired)]
        [TestCase(MessageCode.LeaderboardLoadFailed)]
        [TestCase(MessageCode.ProfileAccessDenied)]
        [TestCase(MessageCode.ProfileUnavailable)]
        [TestCase(MessageCode.ProfileNotFound)]
        [TestCase(MessageCode.ProfileAccountDeleted)]
        [TestCase(MessageCode.ProfileInvalidBiography)]
        [TestCase(MessageCode.ProfileSaveUnconfirmed)]
        [TestCase(MessageCode.ProfileConnectionFailed)]
        [TestCase(MessageCode.ProfileConnectionTimeout)]
        [TestCase(MessageCode.ProfileClientConfigurationInvalid)]
        [TestCase(MessageCode.ProfileImageSizeExceeded)]
        [TestCase(MessageCode.ProfileImageInvalidFormat)]
        [TestCase(MessageCode.ProfileImageDimensionsExceeded)]
        [TestCase(MessageCode.ProfileImageAuthenticationRequired)]
        [TestCase(MessageCode.ProfileImageServiceBusy)]
        [TestCase(MessageCode.ProfileImageFileUnavailable)]
        [TestCase(MessageCode.ProfileImageStorageUnavailable)]
        [TestCase(MessageCode.ProfileImageConnectionUnavailable)]
        [TestCase(MessageCode.ProfileImageOperationFailed)]
        [TestCase(MessageCode.AccountDeleted)]
        [TestCase(MessageCode.AccountDeletionUnconfirmed)]
        [TestCase(MessageCode.PasswordChangeDialogUnavailable)]
        [TestCase(MessageCode.PasswordChangeSignInUnavailable)]
        [TestCase(MessageCode.LoginResponseInvalid)]
        [TestCase(MessageCode.ClientConfigurationInvalid)]
        public void ShowError_NewMessageCode_ResolvesLocalizedMessageText(int messageCode)
        {
            _dialogService.ShowError(messageCode);

            Assert.That(_presenter.LastOptions.Message, Is.Not.Null.And.Not.Empty);
        }
    }
}
