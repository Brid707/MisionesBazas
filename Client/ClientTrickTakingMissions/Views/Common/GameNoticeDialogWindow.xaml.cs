using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using View.Properties.Langs;

namespace View.Views
{
    /// <summary>
    /// Borderless modal dialog matching the game's table aesthetic for errors, warnings, notices, and confirmations.
    /// </summary>
    public partial class GameNoticeDialogWindow : Window
    {
        private const string NoticeIconUriPrefix = "pack://application:,,,/View;component/Assets/Images/Icons/";
        private const string ErrorIconUri = NoticeIconUriPrefix + "Icon_Notice_Error.png";
        private const string WarningIconUri = NoticeIconUriPrefix + "Icon_Notice_Warning.png";
        private const string InformationIconUri = NoticeIconUriPrefix + "Icon_Notice_Info.png";
        private const string ConfirmationIconUri = NoticeIconUriPrefix + "Icon_Notice_Confirm.png";
        private const string BlockedIconUri = NoticeIconUriPrefix + "Icon_Notice_Blocked.png";

        public GameNoticeDialogWindow()
            : this(new GameNoticeOptions())
        {
        }

        public GameNoticeDialogWindow(GameNoticeOptions options)
        {
            InitializeComponent();
            ApplyContent(options ?? new GameNoticeOptions());
        }

        private void ApplyContent(GameNoticeOptions options)
        {
            CultureInfo culture = Properties.Langs.Resources.Culture ?? CultureInfo.CurrentUICulture;
            string resolvedTitle = string.IsNullOrWhiteSpace(options.Title)
                ? ResolveDefaultTitle(options.NoticeKind)
                : options.Title;
            TitleTextBlock.Text = (resolvedTitle ?? string.Empty).ToUpper(culture);
            Title = resolvedTitle ?? string.Empty;
            MessageTextBlock.Text = options.Message ?? string.Empty;

            ApplyBadgeIcon(options);
            ApplyButtons(options, culture);
        }

        private void ApplyBadgeIcon(GameNoticeOptions options)
        {
            string resolvedUri = string.IsNullOrWhiteSpace(options.IconResourceUri)
                ? ResolveDefaultIconUri(options.NoticeKind)
                : options.IconResourceUri;
            BadgeIconImage.Source = new BitmapImage(new Uri(resolvedUri, UriKind.Absolute));
        }

        private void ApplyButtons(GameNoticeOptions options, CultureInfo culture)
        {
            bool isConfirmation = options.NoticeKind == GameNoticeKind.Confirmation;
            string defaultPrimary = isConfirmation
                ? DialogResources.Dialog_Button_Yes
                : DialogResources.Dialog_Button_Accept;
            string resolvedPrimary = string.IsNullOrWhiteSpace(options.PrimaryButtonText)
                ? defaultPrimary
                : options.PrimaryButtonText;

            AcceptButton.Content = (resolvedPrimary ?? string.Empty).ToUpper(culture);

            if (isConfirmation || !string.IsNullOrWhiteSpace(options.SecondaryButtonText))
            {
                string resolvedSecondary = string.IsNullOrWhiteSpace(options.SecondaryButtonText)
                    ? DialogResources.Dialog_Button_No
                    : options.SecondaryButtonText;
                SecondaryButton.Content = (resolvedSecondary ?? string.Empty).ToUpper(culture);
                SecondaryButton.Visibility = Visibility.Visible;
            }
            else
            {
                SecondaryButton.Visibility = Visibility.Collapsed;
            }
        }

        private static string ResolveDefaultIconUri(GameNoticeKind noticeKind)
        {
            string iconUri;
            switch (noticeKind)
            {
                case GameNoticeKind.Information:
                    iconUri = InformationIconUri;
                    break;
                case GameNoticeKind.Warning:
                    iconUri = WarningIconUri;
                    break;
                case GameNoticeKind.Confirmation:
                    iconUri = ConfirmationIconUri;
                    break;
                case GameNoticeKind.Blocked:
                    iconUri = BlockedIconUri;
                    break;
                default:
                    iconUri = ErrorIconUri;
                    break;
            }

            return iconUri;
        }

        private static string ResolveDefaultTitle(GameNoticeKind noticeKind)
        {
            string title;
            switch (noticeKind)
            {
                case GameNoticeKind.Information:
                    title = DialogResources.Dialog_Title_Information;
                    break;
                case GameNoticeKind.Warning:
                    title = DialogResources.Dialog_Title_Warning;
                    break;
                case GameNoticeKind.Confirmation:
                    title = DialogResources.Dialog_Title_Confirmation;
                    break;
                case GameNoticeKind.Blocked:
                    title = DialogResources.Dialog_Title_Blocked;
                    break;
                default:
                    title = DialogResources.Dialog_Title_Error;
                    break;
            }

            return title;
        }

        private void OnAcceptButtonClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void OnSecondaryButtonClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnDialogMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
