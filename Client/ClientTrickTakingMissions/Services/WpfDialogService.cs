using System.Collections.Generic;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Properties.Langs;
using View.Views;
using ViewModel.Constants;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>
    /// WPF implementation of <see cref="IDialogService"/> that maps integer message codes to localized modal dialogs.
    /// </summary>
    public sealed class WpfDialogService : IDialogService
    {
        private const string UserNotFoundResourceKey = "Profile_Lookup_UserNotFound";
        private const string LobbyKickedReentryDeniedResourceKey = "Lobby_Error_KickedParticipantReentryDenied";
        private const string LobbyConnectionLostResourceKey = "Lobby_Error_ConnectionLostReturnedToMenu";
        private const string LobbyHostRequiredResourceKey = "Lobby_Error_HostRequired";
        private const string LobbyConfigurationInvalidResourceKey = "Lobby_Error_ConfigurationInvalid";
        private const string LobbyMatchInProgressResourceKey = "Lobby_Error_MatchInProgress";
        private const string LobbyDisbandedResourceKey = "Lobby_Message_Disbanded";
        private const string LobbyStartFailedResourceKey = "Match_Error_StartFailed";
        private const string LobbyConfirmKickResourceKey = "Lobby_Dialog_ConfirmKick";
        private const string MatchConfirmExitResourceKey = "Match_Dialog_ConfirmExit";
        private const string MatchReturnedByDepartureResourceKey = "Match_Message_ReturnedToLobbyByDeparture";
        private const string MatchReturnedByVoteResourceKey = "Match_Message_ReturnedToLobbyByVote";
        private const string MatchDisconnectedTimeoutResourceKey = "Match_Message_DisconnectedTimeout";
        private const string RegisterEmailBlockedResourceKey = "Register_Error_EmailPermanentlyBlocked";
        private const string ChatStorageUnavailableResourceKey = "Account_Error_StorageUnavailable";
        private const string ChatAccountBannedResourceKey = "Chat_Error_AccountBanned";
        private const string LoginResponseInvalidResourceKey = "Credential_Error_LoginResponseInvalid";
        private const string ClientConfigurationInvalidResourceKey = "Credential_Error_ClientConfigurationInvalid";
        private const string AccountDeletedResourceKey = "AccountDeletion_Status_Deleted";
        private const string PasswordChangeDialogUnavailableResourceKey =
            "Credential_Error_ChangePasswordViewUnavailable";
        private const string PasswordChangeSignInUnavailableResourceKey =
            "Credential_Error_ChangePasswordSignInUnavailable";
        private const string AccountSessionSignInUnavailableResourceKey = "Account_Error_SignInUnavailable";
        private const string FriendsStorageUnavailableResourceKey = "Friends_Error_StorageUnavailable";
        private const string FriendRequestsStorageUnavailableResourceKey = "FriendRequests_Error_StorageUnavailable";
        private const string ProfileOpenUnavailableResourceKey = "Profile_Error_OpenUnavailable";
        private const string ProfileReturnUnavailableResourceKey = "Profile_Error_ReturnUnavailable";
        private const string AccountSessionExpiredResourceKey = "Account_Error_SessionExpired";
        private const string AccountDeletionUnconfirmedResourceKey = "AccountDeletion_Error_ResultUnconfirmed";
        private const string FriendConfirmDeleteResourceKey = "FriendsBar_Dialog_ConfirmDelete";
        private const string FriendInvitationSentResourceKey = "FriendsBar_Message_InvitationSent";
        private const string FriendRequestDuplicateResourceKey = "FriendsBar_Error_RequestDuplicate";
        private const string FriendPlayerBlockedResourceKey = "FriendsBar_Error_PlayerBlocked";
        private const string FriendInvalidStateResourceKey = "FriendsBar_Error_InvalidState";
        private const string FriendValidationFailedResourceKey = "FriendsBar_Error_ValidationFailed";
        private const string FriendSessionRequiredResourceKey = "FriendsBar_Error_SessionRequired";
        private const string LeaderboardLoadFailedResourceKey = "ScoreBoard_Error_LoadFailed";
        private const string ProfileAccessDeniedResourceKey = "Profile_Error_AccessDenied";
        private const string ProfileUnavailableResourceKey = "Profile_Error_ProfileUnavailable";
        private const string ProfileNotFoundResourceKey = "Profile_Error_ProfileNotFound";
        private const string ProfileAccountDeletedResourceKey = "Profile_Error_AccountDeleted";
        private const string ProfileInvalidBiographyResourceKey = "Profile_Error_InvalidBiography";
        private const string ProfileSaveUnconfirmedResourceKey = "Profile_Error_SaveUnconfirmed";
        private const string ProfileConnectionFailedResourceKey = "Profile_Error_ConnectionFailed";
        private const string ProfileConnectionTimeoutResourceKey = "Profile_Error_ConnectionTimeout";
        private const string ProfileClientConfigInvalidResourceKey = "Profile_Error_ClientConfigurationInvalid";
        private const string LogMissingResourceKeyMapping =
            "No resource key mapping exists for MessageCode={MessageCode}.";
        private const string LogMissingResourceText =
            "Missing localized resource text for ResourceKey={ResourceKey} (MessageCode={MessageCode}).";

        private static readonly Dictionary<int, string> ResourceKeys = new Dictionary<int, string>
        {
            { MessageCode.LobbyKickedParticipantReentryDenied, LobbyKickedReentryDeniedResourceKey },
            { MessageCode.LobbyKickedNotice, nameof(Resources.Lobby_Message_KickedNotice) },
            { MessageCode.LobbyConnectionLost, LobbyConnectionLostResourceKey },
            { MessageCode.LobbyHostRequired, LobbyHostRequiredResourceKey },
            { MessageCode.LobbyConfigurationInvalid, LobbyConfigurationInvalidResourceKey },
            { MessageCode.LobbyMatchInProgress, LobbyMatchInProgressResourceKey },
            { MessageCode.LobbyDisbanded, LobbyDisbandedResourceKey },
            { MessageCode.LobbyStartFailed, LobbyStartFailedResourceKey },
            { MessageCode.LobbyConfirmKickPlayer, LobbyConfirmKickResourceKey },
            { MessageCode.MatchConfirmExit, MatchConfirmExitResourceKey },
            { MessageCode.MatchReturnedToLobbyByDeparture, MatchReturnedByDepartureResourceKey },
            { MessageCode.MatchReturnedToLobbyByVote, MatchReturnedByVoteResourceKey },
            { MessageCode.MatchDisconnectedTimeout, MatchDisconnectedTimeoutResourceKey },
            { MessageCode.RegisterEmailPermanentlyBlocked, RegisterEmailBlockedResourceKey },
            { MessageCode.AccountDeleted, AccountDeletedResourceKey },
            { MessageCode.AccountDeletionUnconfirmed, AccountDeletionUnconfirmedResourceKey },
            { MessageCode.PasswordChangeDialogUnavailable, PasswordChangeDialogUnavailableResourceKey },
            { MessageCode.PasswordChangeSignInUnavailable, PasswordChangeSignInUnavailableResourceKey },
            { MessageCode.AccountSessionExpired, AccountSessionExpiredResourceKey },
            { MessageCode.ProfileOpenUnavailable, ProfileOpenUnavailableResourceKey },
            { MessageCode.ProfileReturnUnavailable, ProfileReturnUnavailableResourceKey },
            { MessageCode.FriendsStorageUnavailable, FriendsStorageUnavailableResourceKey },
            { MessageCode.FriendRequestsStorageUnavailable, FriendRequestsStorageUnavailableResourceKey },
            { MessageCode.AccountSessionSignInUnavailable, AccountSessionSignInUnavailableResourceKey },
            { MessageCode.EmptyEmail, nameof(Resources.Login_Error_EmptyEmail) },
            { MessageCode.EmptyPassword, nameof(Resources.Login_Error_EmptyPassword) },
            { MessageCode.ChatStorageUnavailable, ChatStorageUnavailableResourceKey },
            { MessageCode.ChatAccountBanned, ChatAccountBannedResourceKey },
            { MessageCode.LoginResponseInvalid, LoginResponseInvalidResourceKey },
            { MessageCode.ClientConfigurationInvalid, ClientConfigurationInvalidResourceKey },
            { MessageCode.InvalidCredentials, nameof(Resources.Login_Error_InvalidCredentials) },
            { MessageCode.RegisterInvalidEmail, nameof(Resources.Register_Error_InvalidEmail) },
            { MessageCode.RegisterEmptyEmail, nameof(Resources.Register_Error_EmptyEmail) },
            { MessageCode.RegisterEmptyUsername, nameof(Resources.Register_Error_EmptyUsername) },
            { MessageCode.RegisterEmptyPassword, nameof(Resources.Register_Error_EmptyPassword) },
            {
                MessageCode.RegisterEmptyPasswordConfirmation,
                nameof(Resources.Register_Error_EmptyPasswordConfirmation)
            },
            { MessageCode.RegisterPasswordMismatch, nameof(Resources.Register_Error_PasswordMismatch) },
            { MessageCode.RegisterPasswordRuleLength, nameof(Resources.Register_Error_PasswordRuleLength) },
            { MessageCode.RegisterPasswordRuleSpecialChar, nameof(Resources.Register_Error_PasswordRuleSpecialChar) },
            { MessageCode.RegisterPasswordRuleNumber, nameof(Resources.Register_Error_PasswordRuleNumber) },
            { MessageCode.RegisterEmailAlreadyRegistered, nameof(Resources.Register_Error_EmailAlreadyRegistered) },
            {
                MessageCode.RegisterUsernameAlreadyRegistered,
                nameof(Resources.Register_Error_UsernameAlreadyRegistered)
            },
            { MessageCode.RegisterSuccess, nameof(Resources.Register_Message_Success) },
            { MessageCode.EnterGameCodeEmptyCode, nameof(Resources.EnterGameCode_Error_EmptyCode) },
            { MessageCode.EnterGameCodeInvalidCode, nameof(Resources.EnterGameCode_Error_InvalidCode) },
            { MessageCode.EnterGameCodeLobbyAlreadyFull, nameof(Resources.EnterGameCode_Error_LobbyAlreadyFull) },
            { MessageCode.FriendUserNotFound, UserNotFoundResourceKey },
            { MessageCode.FriendConfirmDelete, FriendConfirmDeleteResourceKey },
            { MessageCode.FriendInvitationSent, FriendInvitationSentResourceKey },
            { MessageCode.FriendRequestDuplicate, FriendRequestDuplicateResourceKey },
            { MessageCode.FriendPlayerBlocked, FriendPlayerBlockedResourceKey },
            { MessageCode.FriendInvalidState, FriendInvalidStateResourceKey },
            { MessageCode.FriendValidationFailed, FriendValidationFailedResourceKey },
            { MessageCode.FriendSessionRequired, FriendSessionRequiredResourceKey },
            { MessageCode.EmptyFriendUsername, nameof(Resources.Register_Error_EmptyUsername) },
            { MessageCode.LeaderboardLoadFailed, LeaderboardLoadFailedResourceKey },
            { MessageCode.ProfileAccessDenied, ProfileAccessDeniedResourceKey },
            { MessageCode.ProfileUnavailable, ProfileUnavailableResourceKey },
            { MessageCode.ProfileNotFound, ProfileNotFoundResourceKey },
            { MessageCode.ProfileAccountDeleted, ProfileAccountDeletedResourceKey },
            { MessageCode.ProfileInvalidBiography, ProfileInvalidBiographyResourceKey },
            { MessageCode.ProfileSaveUnconfirmed, ProfileSaveUnconfirmedResourceKey },
            { MessageCode.ProfileConnectionFailed, ProfileConnectionFailedResourceKey },
            { MessageCode.ProfileConnectionTimeout, ProfileConnectionTimeoutResourceKey },
            { MessageCode.ProfileClientConfigurationInvalid, ProfileClientConfigInvalidResourceKey },
            { MessageCode.ProfileImageSizeExceeded, nameof(Resources.Profile_Error_ImageSizeExceeded) },
            { MessageCode.ProfileImageInvalidFormat, nameof(Resources.Profile_Error_InvalidImageFormat) },
            { MessageCode.ProfileImageDimensionsExceeded, nameof(Resources.Profile_Error_ImageDimensionsExceeded) },
            {
                MessageCode.ProfileImageAuthenticationRequired,
                nameof(Resources.Profile_Error_ImageAuthenticationRequired)
            },
            { MessageCode.ProfileImageServiceBusy, nameof(Resources.Profile_Error_ImageServiceBusy) },
            { MessageCode.ProfileImageFileUnavailable, nameof(Resources.Profile_Error_ImageFileUnavailable) },
            { MessageCode.ProfileImageStorageUnavailable, nameof(Resources.Profile_Error_ImageStorageUnavailable) },
            {
                MessageCode.ProfileImageConnectionUnavailable,
                nameof(Resources.Profile_Error_ImageConnectionUnavailable)
            },
            { MessageCode.ProfileImageOperationFailed, nameof(Resources.Profile_Error_ImageOperationFailed) },
            { MessageCode.ConnectionFailed, nameof(Resources.Common_Error_ConnectionFailed) },
            { MessageCode.RequestTimeout, nameof(Resources.Common_Error_Timeout) },
            { MessageCode.CommunicationError, nameof(Resources.Common_Error_Communication) },
            { MessageCode.UnexpectedError, nameof(Resources.Common_Error_Unexpected) }
        };

        private static readonly Dictionary<int, GameNoticeContext> NoticeContexts =
            new Dictionary<int, GameNoticeContext>
            {
                { MessageCode.ConnectionFailed, CreateConnectionErrorContext() },
                { MessageCode.RequestTimeout, CreateConnectionErrorContext() },
                { MessageCode.CommunicationError, CreateConnectionErrorContext() },
                { MessageCode.LobbyConnectionLost, CreateConnectionErrorContext() },
                { MessageCode.MatchDisconnectedTimeout, CreateConnectionErrorContext() },
                { MessageCode.ProfileConnectionFailed, CreateConnectionErrorContext() },
                { MessageCode.ProfileConnectionTimeout, CreateConnectionErrorContext() },
                { MessageCode.ProfileImageConnectionUnavailable, CreateConnectionErrorContext() },
                { MessageCode.ChatStorageUnavailable, CreateErrorContext() },
                { MessageCode.LoginResponseInvalid, CreateErrorContext() },
                { MessageCode.ClientConfigurationInvalid, CreateErrorContext() },
                { MessageCode.LeaderboardLoadFailed, CreateErrorContext() },
                { MessageCode.ProfileUnavailable, CreateErrorContext() },
                { MessageCode.ProfileClientConfigurationInvalid, CreateErrorContext() },
                { MessageCode.ProfileImageServiceBusy, CreateErrorContext() },
                { MessageCode.ProfileImageStorageUnavailable, CreateErrorContext() },
                { MessageCode.ProfileImageOperationFailed, CreateErrorContext() },
                { MessageCode.PasswordChangeDialogUnavailable, CreateErrorContext() },
                { MessageCode.PasswordChangeSignInUnavailable, CreateErrorContext() },
                { MessageCode.AccountSessionExpired, CreateWarningContext() },
                { MessageCode.ProfileOpenUnavailable, CreateErrorContext() },
                { MessageCode.ProfileReturnUnavailable, CreateErrorContext() },
                { MessageCode.FriendsStorageUnavailable, CreateWarningContext() },
                { MessageCode.FriendRequestsStorageUnavailable, CreateWarningContext() },
                { MessageCode.AccountSessionSignInUnavailable, CreateErrorContext() },
                { MessageCode.UnexpectedError, CreateErrorContext() },
                { MessageCode.ChatAccountBanned, CreateBlockedContext() },
                { MessageCode.RegisterEmailPermanentlyBlocked, CreateBlockedContext() },
                { MessageCode.LobbyKickedParticipantReentryDenied, CreateBlockedContext() },
                { MessageCode.LobbyKickedNotice, CreateBlockedContext() },
                { MessageCode.LobbyHostRequired, CreateBlockedContext() },
                { MessageCode.FriendPlayerBlocked, CreateBlockedContext() },
                { MessageCode.FriendSessionRequired, CreateBlockedContext() },
                { MessageCode.ProfileAccessDenied, CreateBlockedContext() },
                { MessageCode.ProfileAccountDeleted, CreateBlockedContext() },
                { MessageCode.ProfileImageAuthenticationRequired, CreateBlockedContext() },
                { MessageCode.EnterGameCodeLobbyAlreadyFull, CreateLobbyFullContext() },
                { MessageCode.LobbyConfigurationInvalid, CreateLobbyNoticeContext(GameNoticeKind.Warning) },
                { MessageCode.LobbyMatchInProgress, CreateLobbyNoticeContext(GameNoticeKind.Warning) },
                { MessageCode.LobbyDisbanded, CreateLobbyNoticeContext(GameNoticeKind.Warning) },
                { MessageCode.LobbyStartFailed, CreateLobbyNoticeContext(GameNoticeKind.Warning) },
                { MessageCode.MatchReturnedToLobbyByDeparture, CreateLobbyNoticeContext(GameNoticeKind.Information) },
                { MessageCode.MatchReturnedToLobbyByVote, CreateLobbyNoticeContext(GameNoticeKind.Information) },
                { MessageCode.FriendUserNotFound, CreateUserNotFoundContext() },
                { MessageCode.ProfileNotFound, CreateUserNotFoundContext() },
                { MessageCode.AccountDeletionUnconfirmed, CreateWarningContext() },
                { MessageCode.ProfileSaveUnconfirmed, CreateWarningContext() },
                { MessageCode.FriendRequestDuplicate, CreateWarningContext() },
                { MessageCode.FriendInvalidState, CreateWarningContext() },
                { MessageCode.ProfileImageFileUnavailable, CreateWarningContext() },
                { MessageCode.EmptyEmail, CreateInvalidDataContext() },
                { MessageCode.EmptyPassword, CreateInvalidDataContext() },
                { MessageCode.InvalidCredentials, CreateInvalidDataContext() },
                { MessageCode.RegisterInvalidEmail, CreateInvalidDataContext() },
                { MessageCode.RegisterEmptyEmail, CreateInvalidDataContext() },
                { MessageCode.RegisterEmptyUsername, CreateInvalidDataContext() },
                { MessageCode.RegisterEmptyPassword, CreateInvalidDataContext() },
                { MessageCode.RegisterEmptyPasswordConfirmation, CreateInvalidDataContext() },
                { MessageCode.RegisterPasswordMismatch, CreateInvalidDataContext() },
                { MessageCode.RegisterPasswordRuleLength, CreateInvalidDataContext() },
                { MessageCode.RegisterPasswordRuleSpecialChar, CreateInvalidDataContext() },
                { MessageCode.RegisterPasswordRuleNumber, CreateInvalidDataContext() },
                { MessageCode.RegisterEmailAlreadyRegistered, CreateInvalidDataContext() },
                { MessageCode.RegisterUsernameAlreadyRegistered, CreateInvalidDataContext() },
                { MessageCode.EnterGameCodeEmptyCode, CreateInvalidDataContext() },
                { MessageCode.EnterGameCodeInvalidCode, CreateInvalidDataContext() },
                { MessageCode.EmptyFriendUsername, CreateInvalidDataContext() },
                { MessageCode.FriendValidationFailed, CreateInvalidDataContext() },
                { MessageCode.ProfileInvalidBiography, CreateInvalidDataContext() },
                { MessageCode.ProfileImageSizeExceeded, CreateInvalidDataContext() },
                { MessageCode.ProfileImageInvalidFormat, CreateInvalidDataContext() },
                { MessageCode.ProfileImageDimensionsExceeded, CreateInvalidDataContext() },
                { MessageCode.RegisterSuccess, CreateInformationContext() },
                { MessageCode.AccountDeleted, CreateInformationContext() },
                { MessageCode.FriendInvitationSent, CreateInformationContext() },
                { MessageCode.MatchConfirmExit, CreateConfirmationContext() },
                { MessageCode.LobbyConfirmKickPlayer, CreateConfirmationContext() },
                { MessageCode.FriendConfirmDelete, CreateConfirmationContext() }
            };

        private readonly ILoggerService _logger;
        private readonly IGameNoticePresenter _noticePresenter;

        public WpfDialogService(ILoggerService logger, IGameNoticePresenter noticePresenter)
        {
            _logger = logger;
            _noticePresenter = noticePresenter;
        }

        public void ShowInformation(int messageCode)
        {
            ShowAlert(messageCode, GameNoticeKind.Information);
        }

        public void ShowWarning(int messageCode)
        {
            ShowAlert(messageCode, GameNoticeKind.Warning);
        }

        public void ShowError(int messageCode)
        {
            ShowAlert(messageCode, GameNoticeKind.Error);
        }

        public bool IsConfirmationAccepted(int messageCode)
        {
            var options = new GameNoticeOptions
            {
                Title = ResolveTitle(messageCode),
                Message = ResolveMessage(messageCode),
                NoticeKind = GameNoticeKind.Confirmation
            };
            return _noticePresenter.IsNoticeAccepted(options);
        }

        private void ShowAlert(int messageCode, GameNoticeKind defaultKind)
        {
            var options = new GameNoticeOptions
            {
                Title = ResolveTitle(messageCode),
                Message = ResolveMessage(messageCode),
                NoticeKind = ResolveNoticeKind(messageCode, defaultKind)
            };
            _noticePresenter.IsNoticeAccepted(options);
        }

        private string ResolveMessage(int messageCode)
        {
            string resolvedText;

            if (ResourceKeys.TryGetValue(messageCode, out string resourceKey))
            {
                string text = Resources.ResourceManager.GetString(resourceKey, Resources.Culture);
                if (!string.IsNullOrEmpty(text))
                {
                    resolvedText = text;
                }
                else
                {
                    _logger.Warning(LogMissingResourceText, resourceKey, messageCode);
                    resolvedText = resourceKey;
                }
            }
            else
            {
                _logger.Warning(LogMissingResourceKeyMapping, messageCode);
                resolvedText = Resources.Common_Error_Communication;
            }

            return resolvedText;
        }

        private static GameNoticeKind ResolveNoticeKind(int messageCode, GameNoticeKind defaultKind)
        {
            return NoticeContexts.TryGetValue(messageCode, out GameNoticeContext context)
                ? context.NoticeKind
                : defaultKind;
        }

        private static string ResolveTitle(int messageCode)
        {
            string title = null;
            if (NoticeContexts.TryGetValue(messageCode, out GameNoticeContext context))
            {
                string localizedTitle = Resources.ResourceManager.GetString(context.TitleKey, Resources.Culture);
                if (!string.IsNullOrWhiteSpace(localizedTitle))
                {
                    title = localizedTitle;
                }
            }

            return title;
        }

        private static GameNoticeContext CreateErrorContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_Error), GameNoticeKind.Error);
        }

        private static GameNoticeContext CreateConnectionErrorContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_ConnectionError), GameNoticeKind.Error);
        }

        private static GameNoticeContext CreateBlockedContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_Blocked), GameNoticeKind.Blocked);
        }

        private static GameNoticeContext CreateWarningContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_Warning), GameNoticeKind.Warning);
        }

        private static GameNoticeContext CreateUserNotFoundContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_UserNotFound), GameNoticeKind.Warning);
        }

        private static GameNoticeContext CreateLobbyFullContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_LobbyFull), GameNoticeKind.Warning);
        }

        private static GameNoticeContext CreateLobbyNoticeContext(GameNoticeKind noticeKind)
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_LobbyError), noticeKind);
        }

        private static GameNoticeContext CreateInvalidDataContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_InvalidData), GameNoticeKind.Warning);
        }

        private static GameNoticeContext CreateInformationContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_Information), GameNoticeKind.Information);
        }

        private static GameNoticeContext CreateConfirmationContext()
        {
            return new GameNoticeContext(nameof(DialogResources.Dialog_Title_Confirmation),
                GameNoticeKind.Confirmation);
        }
    }
}
