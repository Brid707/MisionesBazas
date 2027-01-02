namespace ViewModel.Constants
{
    /// <summary>
    /// Defines integer constants representing user feedback, validation warnings, and network error messages.
    /// Avoids magic strings and decouples ViewModels from localized resource files.
    /// </summary>
    public static class MessageCode
    {
        public const int None = 0;

        public const int EmptyEmail = 1001;
        public const int EmptyPassword = 1002;
        public const int InvalidCredentials = 1003;
        public const int ChatAccountBanned = 1004;
        public const int ChatStorageUnavailable = 1005;
        public const int LoginResponseInvalid = 1006;
        public const int ClientConfigurationInvalid = 1007;

        public const int RegisterInvalidEmail = 1010;
        public const int RegisterEmptyEmail = 1011;
        public const int RegisterEmptyUsername = 1012;
        public const int RegisterEmptyPassword = 1013;
        public const int RegisterEmptyPasswordConfirmation = 1014;
        public const int RegisterPasswordMismatch = 1015;
        public const int RegisterPasswordRuleLength = 1016;
        public const int RegisterPasswordRuleSpecialChar = 1017;
        public const int RegisterPasswordRuleNumber = 1018;
        public const int RegisterEmailAlreadyRegistered = 1019;
        public const int RegisterUsernameAlreadyRegistered = 1020;
        public const int RegisterSuccess = 1021;
        public const int RegisterEmailPermanentlyBlocked = 1022;
        public const int AccountDeleted = 1023;
        public const int AccountDeletionUnconfirmed = 1024;
        public const int AccountStorageUnavailable = 201;

        public const int EnterGameCodeEmptyCode = 1030;
        public const int EnterGameCodeInvalidCode = 1031;
        public const int EnterGameCodeLobbyAlreadyFull = 1032;
        public const int LobbyHostRequired = 1033;
        public const int LobbyConfigurationInvalid = 1034;
        public const int LobbyMatchInProgress = 1035;
        public const int LobbyKickedParticipantReentryDenied = 1036;
        public const int MatchConfirmExit = 1037;
        public const int MatchReturnedToLobbyByDeparture = 1038;
        public const int MatchReturnedToLobbyByVote = 1039;
        public const int LobbyKickedNotice = 1040;
        public const int MatchDisconnectedTimeout = 1041;
        public const int LobbyConnectionLost = 1042;
        public const int LobbyDisbanded = 1043;
        public const int LobbyStartFailed = 1044;
        public const int LobbyConfirmKickPlayer = 1045;

        public const int EmptyFriendUsername = 1050;
        public const int FriendUserNotFound = 1051;
        public const int FriendConfirmDelete = 1052;
        public const int FriendInvitationSent = 1053;
        public const int FriendRequestDuplicate = 1054;
        public const int FriendPlayerBlocked = 1055;
        public const int FriendInvalidState = 1056;
        public const int FriendValidationFailed = 1057;
        public const int FriendSessionRequired = 1058;

        public const int LeaderboardLoadFailed = 1070;
        public const int ProfileAccessDenied = 1071;
        public const int ProfileUnavailable = 1072;
        public const int ProfileNotFound = 1073;
        public const int ProfileAccountDeleted = 1074;
        public const int ProfileInvalidBiography = 1075;
        public const int ProfileSaveUnconfirmed = 1076;
        public const int ProfileConnectionFailed = 1077;
        public const int ProfileConnectionTimeout = 1078;
        public const int ProfileClientConfigurationInvalid = 1079;
        public const int ProfileImageSizeExceeded = 1080;
        public const int ProfileImageInvalidFormat = 1081;
        public const int ProfileImageDimensionsExceeded = 1082;
        public const int ProfileImageAuthenticationRequired = 1083;
        public const int ProfileImageServiceBusy = 1084;
        public const int ProfileImageFileUnavailable = 1085;
        public const int ProfileImageStorageUnavailable = 1086;
        public const int ProfileImageConnectionUnavailable = 1087;
        public const int ProfileImageOperationFailed = 1088;

        public const int PasswordChangeDialogUnavailable = 1089;
        public const int PasswordChangeSignInUnavailable = 1090;

        public const int AccountSessionExpired = 1091;
        public const int AccountSessionSignInUnavailable = 1092;

        public const int FriendsStorageUnavailable = 1093;
        public const int FriendRequestsStorageUnavailable = 1094;

        public const int ProfileOpenUnavailable = 1095;
        public const int ProfileReturnUnavailable = 1096;

        public const int ConnectionFailed = 2001;
        public const int RequestTimeout = 2002;
        public const int CommunicationError = 2003;
        public const int UnexpectedError = 2004;
    }
}
