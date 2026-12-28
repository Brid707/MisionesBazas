using System;
using System.Collections.Generic;
using System.Windows;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>
    /// WPF implementation of <see cref="IDialogService"/> that maps integer message codes to localized strings.
    /// </summary>
    public sealed class WpfDialogService : IDialogService
    {
        private const string UserNotFoundResourceKey = "Profile_Lookup_UserNotFound";
        private const string LogMissingResourceKeyMapping =
            "No resource key mapping exists for MessageCode={MessageCode}.";
        private const string LogMissingResourceText =
            "Missing localized resource text for ResourceKey={ResourceKey} (MessageCode={MessageCode}).";

        private static readonly Dictionary<int, string> ResourceKeys = new Dictionary<int, string>
        {
            { MessageCode.LobbyKickedParticipantReentryDenied, "Lobby_Error_KickedParticipantReentryDenied" },
            { MessageCode.LobbyKickedNotice, nameof(View.Properties.Langs.Resources.Lobby_Message_KickedNotice) },
            { MessageCode.LobbyConnectionLost, "Lobby_Error_ConnectionLostReturnedToMenu" },
            { MessageCode.LobbyHostRequired, "Lobby_Error_HostRequired" },
            { MessageCode.LobbyConfigurationInvalid, "Lobby_Error_ConfigurationInvalid" },
            { MessageCode.LobbyMatchInProgress, "Lobby_Error_MatchInProgress" },
            { MessageCode.MatchConfirmExit, "Match_Dialog_ConfirmExit" },
            { MessageCode.MatchReturnedToLobbyByDeparture, "Match_Message_ReturnedToLobbyByDeparture" },
            { MessageCode.MatchReturnedToLobbyByVote, "Match_Message_ReturnedToLobbyByVote" },
            { MessageCode.MatchDisconnectedTimeout, "Match_Message_DisconnectedTimeout" },
            { MessageCode.RegisterEmailPermanentlyBlocked, "Register_Error_EmailPermanentlyBlocked" },
            { MessageCode.EmptyEmail, nameof(View.Properties.Langs.Resources.Login_Error_EmptyEmail) },
            { MessageCode.EmptyPassword, nameof(View.Properties.Langs.Resources.Login_Error_EmptyPassword) },
            { MessageCode.ChatStorageUnavailable, "Account_Error_StorageUnavailable" },
            { MessageCode.ChatAccountBanned, "Chat_Error_AccountBanned" },
            { MessageCode.InvalidCredentials, nameof(View.Properties.Langs.Resources.Login_Error_InvalidCredentials) },
            { MessageCode.RegisterInvalidEmail, nameof(View.Properties.Langs.Resources.Register_Error_InvalidEmail) },
            { MessageCode.RegisterEmptyEmail, nameof(View.Properties.Langs.Resources.Register_Error_EmptyEmail) },
            { MessageCode.RegisterEmptyUsername, nameof(View.Properties.Langs.Resources.Register_Error_EmptyUsername) },
            { MessageCode.RegisterEmptyPassword, nameof(View.Properties.Langs.Resources.Register_Error_EmptyPassword) },
            {
                MessageCode.RegisterEmptyPasswordConfirmation,
                nameof(View.Properties.Langs.Resources.Register_Error_EmptyPasswordConfirmation)
            },
            {
                MessageCode.RegisterPasswordMismatch,
                nameof(View.Properties.Langs.Resources.Register_Error_PasswordMismatch)
            },
            {
                MessageCode.RegisterPasswordRuleLength,
                nameof(View.Properties.Langs.Resources.Register_Error_PasswordRuleLength)
            },
            {
                MessageCode.RegisterPasswordRuleSpecialChar,
                nameof(View.Properties.Langs.Resources.Register_Error_PasswordRuleSpecialChar)
            },
            {
                MessageCode.RegisterPasswordRuleNumber,
                nameof(View.Properties.Langs.Resources.Register_Error_PasswordRuleNumber)
            },
            {
                MessageCode.RegisterEmailAlreadyRegistered,
                nameof(View.Properties.Langs.Resources.Register_Error_EmailAlreadyRegistered)
            },
            {
                MessageCode.RegisterUsernameAlreadyRegistered,
                nameof(View.Properties.Langs.Resources.Register_Error_UsernameAlreadyRegistered)
            },
            { MessageCode.RegisterSuccess, nameof(View.Properties.Langs.Resources.Register_Message_Success) },
            {
                MessageCode.EnterGameCodeEmptyCode,
                nameof(View.Properties.Langs.Resources.EnterGameCode_Error_EmptyCode)
            },
            {
                MessageCode.EnterGameCodeInvalidCode,
                nameof(View.Properties.Langs.Resources.EnterGameCode_Error_InvalidCode)
            },
            {
                MessageCode.EnterGameCodeLobbyAlreadyFull,
                nameof(View.Properties.Langs.Resources.EnterGameCode_Error_LobbyAlreadyFull)
            },
            {
                MessageCode.FriendUserNotFound, UserNotFoundResourceKey
            },
            { MessageCode.EmptyFriendUsername, nameof(View.Properties.Langs.Resources.Register_Error_EmptyUsername) },
            { MessageCode.ConnectionFailed, nameof(View.Properties.Langs.Resources.Common_Error_ConnectionFailed) },
            { MessageCode.RequestTimeout, nameof(View.Properties.Langs.Resources.Common_Error_Timeout) },
            { MessageCode.CommunicationError, nameof(View.Properties.Langs.Resources.Common_Error_Communication) },
            { MessageCode.UnexpectedError, nameof(View.Properties.Langs.Resources.Common_Error_Unexpected) }
        };

        private readonly ILoggerService _logger;

        public WpfDialogService()
            : this(ClientLoggingRuntime.CreateLogger<WpfDialogService>())
        {
        }

        public WpfDialogService(ILoggerService logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Displays an informational alert box mapped from an integer message code.
        /// </summary>
        /// <param name="messageCode">The integer identifier from <see cref="MessageCode"/>.</param>
        public void ShowInformation(int messageCode)
        {
            string message = ResolveMessage(messageCode);
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                MessageBox.Show(message,
                    View.Properties.Langs.Resources.Common_Title_Application,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            });
        }

        /// <summary>
        /// Displays a warning alert box mapped from an integer message code.
        /// </summary>
        /// <param name="messageCode">The integer identifier from <see cref="MessageCode"/>.</param>
        public void ShowWarning(int messageCode)
        {
            string message = ResolveMessage(messageCode);
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                MessageBox.Show(message,
                    View.Properties.Langs.Resources.Common_Title_Application,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            });
        }

        /// <summary>
        /// Displays an error alert box mapped from an integer message code.
        /// </summary>
        /// <param name="messageCode">The integer identifier from <see cref="MessageCode"/>.</param>
        public void ShowError(int messageCode)
        {
            string message = ResolveMessage(messageCode);
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                MessageBox.Show(message,
                    View.Properties.Langs.Resources.Common_Title_Application,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            });
        }

        /// <summary>
        /// Displays a yes/no confirmation prompt mapped from an integer message code.
        /// </summary>
        /// <param name="messageCode">The integer identifier from <see cref="MessageCode"/>.</param>
        /// <returns>
        /// <see langword="true"/> when the user confirms the action; otherwise <see langword="false"/>.
        /// </returns>
        public bool IsConfirmationAccepted(int messageCode)
        {
            string message = ResolveMessage(messageCode);
            bool isConfirmed = false;

            if (Application.Current?.Dispatcher != null)
            {
                isConfirmed = Application.Current.Dispatcher.Invoke(() =>
                    MessageBox.Show(message,
                        View.Properties.Langs.Resources.Common_Title_Application,
                        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes);
            }

            return isConfirmed;
        }

        private string ResolveMessage(int messageCode)
        {
            string resolvedText;

            if (ResourceKeys.TryGetValue(messageCode, out string resourceKey))
            {
                string text = View.Properties.Langs.Resources.ResourceManager.GetString(resourceKey,
                    View.Properties.Langs.Resources.Culture);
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
                resolvedText = View.Properties.Langs.Resources.Common_Error_Communication;
            }

            return resolvedText;
        }
    }
}
