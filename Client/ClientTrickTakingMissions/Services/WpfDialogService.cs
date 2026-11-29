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
        private const string LogMissingResourceKeyMapping =
            "No resource key mapping exists for MessageCode={MessageCode}.";
        private const string LogMissingResourceText =
            "Missing localized resource text for ResourceKey={ResourceKey} (MessageCode={MessageCode}).";

        private static readonly Dictionary<int, string> ResourceKeys = new Dictionary<int, string>
        {
            { MessageCode.LobbyKickedParticipantReentryDenied, "Lobby_KickedParticipantReentryDenied" },
            { MessageCode.LobbyKickedNotice, nameof(View.Properties.Langs.Resources.Lobby_KickedNotice) },
            { MessageCode.LobbyHostRequired, "Lobby_HostRequired" },
            { MessageCode.LobbyConfigurationInvalid, "Lobby_ConfigurationInvalid" },
            { MessageCode.LobbyMatchInProgress, "Lobby_MatchInProgress" },
            { MessageCode.MatchConfirmExit, "Match_ConfirmExit" },
            { MessageCode.MatchReturnedToLobbyByDeparture, "Match_ReturnedToLobbyByDeparture" },
            { MessageCode.MatchReturnedToLobbyByVote, "Match_ReturnedToLobbyByVote" },
            { MessageCode.RegisterEmailPermanentlyBlocked, "Register_EmailPermanentlyBlocked" },
            { MessageCode.EmptyEmail, nameof(View.Properties.Langs.Resources.Login_EmptyEmail) },
            { MessageCode.EmptyPassword, nameof(View.Properties.Langs.Resources.Login_EmptyPassword) },
            { MessageCode.ChatStorageUnavailable, "Account_StorageUnavailable" },
            { MessageCode.ChatAccountBanned, "Chat_AccountBanned" },
            { MessageCode.InvalidCredentials, nameof(View.Properties.Langs.Resources.Login_InvalidCredentials) },
            { MessageCode.RegisterInvalidEmail, nameof(View.Properties.Langs.Resources.Register_InvalidEmail) },
            { MessageCode.RegisterEmptyEmail, nameof(View.Properties.Langs.Resources.Register_EmptyEmail) },
            { MessageCode.RegisterEmptyUsername, nameof(View.Properties.Langs.Resources.Register_EmptyUsername) },
            { MessageCode.RegisterEmptyPassword, nameof(View.Properties.Langs.Resources.Register_EmptyPassword) },
            {
                MessageCode.RegisterEmptyPasswordConfirmation,
                nameof(View.Properties.Langs.Resources.Register_EmptyPasswordConfirmation)
            },
            {
                MessageCode.RegisterPasswordMismatch,
                nameof(View.Properties.Langs.Resources.Register_PasswordMismatch)
            },
            {
                MessageCode.RegisterPasswordRuleLength,
                nameof(View.Properties.Langs.Resources.Register_PasswordRuleLength)
            },
            {
                MessageCode.RegisterPasswordRuleSpecialChar,
                nameof(View.Properties.Langs.Resources.Register_PasswordRuleSpecialChar)
            },
            {
                MessageCode.RegisterPasswordRuleNumber,
                nameof(View.Properties.Langs.Resources.Register_PasswordRuleNumber)
            },
            {
                MessageCode.RegisterEmailAlreadyRegistered,
                nameof(View.Properties.Langs.Resources.Register_EmailAlreadyRegistered)
            },
            {
                MessageCode.RegisterUsernameAlreadyRegistered,
                nameof(View.Properties.Langs.Resources.Register_UsernameAlreadyRegistered)
            },
            { MessageCode.RegisterSuccess, nameof(View.Properties.Langs.Resources.Register_Success) },
            { MessageCode.EnterGameCodeEmptyCode, nameof(View.Properties.Langs.Resources.EnterGameCode_EmptyCode) },
            { MessageCode.EnterGameCodeInvalidCode, nameof(View.Properties.Langs.Resources.EnterGameCode_InvalidCode) },
            {
                MessageCode.EnterGameCodeLobbyAlreadyFull,
                nameof(View.Properties.Langs.Resources.EnterGameCode_LobbyAlreadyFull)
            },
            { MessageCode.EmptyFriendUsername, nameof(View.Properties.Langs.Resources.Register_EmptyUsername) },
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
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
                    View.Properties.Langs.Resources.MainWindow_Title,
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
                    View.Properties.Langs.Resources.MainWindow_Title,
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
                    View.Properties.Langs.Resources.MainWindow_Title,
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
                        View.Properties.Langs.Resources.MainWindow_Title,
                        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes);
            }

            return isConfirmed;
        }

        private string ResolveMessage(int messageCode)
        {
            string resolvedText;

            if (ResourceKeys.TryGetValue(messageCode, out var resourceKey))
            {
                string text = View.Properties.Langs.Resources.ResourceManager.GetString(resourceKey);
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
