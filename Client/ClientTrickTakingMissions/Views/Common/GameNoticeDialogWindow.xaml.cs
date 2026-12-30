using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace View.Views
{
    /// <summary>
    /// Borderless modal dialog matching the game's table aesthetic for errors, warnings, notices, and confirmations.
    /// </summary>
    public partial class GameNoticeDialogWindow : Window
    {
        private const string ErrorBadgeGlyph = "!";
        private const string WarningBadgeGlyph = "!";
        private const string InformationBadgeGlyph = "i";
        private const string ConfirmationBadgeGlyph = "?";
        private const string DefaultAcceptButtonText = "ACEPTAR";
        private const string DefaultYesButtonText = "SÍ";
        private const string DefaultNoButtonText = "NO";
        private const string DefaultErrorTitle = "ERROR";
        private const string DefaultWarningTitle = "ADVERTENCIA";
        private const string DefaultInformationTitle = "INFORMACIÓN";
        private const string DefaultConfirmationTitle = "CONFIRMACIÓN";

        public GameNoticeDialogWindow()
            : this(null, string.Empty, GameNoticeKind.Error)
        {
        }

        public GameNoticeDialogWindow(
            string title,
            string message,
            GameNoticeKind noticeKind = GameNoticeKind.Error,
            string primaryButtonText = null,
            string secondaryButtonText = null)
        {
            InitializeComponent();
            ApplyContent(title, message, noticeKind, primaryButtonText, secondaryButtonText);
        }

        private void ApplyContent(
            string title,
            string message,
            GameNoticeKind noticeKind,
            string primaryButtonText,
            string secondaryButtonText)
        {
            string resolvedTitle = string.IsNullOrWhiteSpace(title) ? ResolveDefaultTitle(noticeKind) : title;
            CultureInfo culture = Properties.Langs.Resources.Culture ?? CultureInfo.CurrentUICulture;
            TitleTextBlock.Text = resolvedTitle.ToUpper(culture);
            Title = resolvedTitle;
            MessageTextBlock.Text = message ?? string.Empty;

            ApplyBadgeAppearance(noticeKind);
            ApplyButtons(noticeKind, primaryButtonText, secondaryButtonText);
        }

        private void ApplyBadgeAppearance(GameNoticeKind noticeKind)
        {
            switch (noticeKind)
            {
                case GameNoticeKind.Information:
                    BadgeBorder.Background = (Brush)FindResource("InfoBadgeBrush");
                    BadgeGlyphTextBlock.Foreground = (Brush)FindResource("BrushTextLight");
                    BadgeGlyphTextBlock.Text = InformationBadgeGlyph;
                    break;
                case GameNoticeKind.Warning:
                    BadgeBorder.Background = (Brush)FindResource("BrushSubmitButtonBackground");
                    BadgeGlyphTextBlock.Foreground = (Brush)FindResource("BrushDarkText");
                    BadgeGlyphTextBlock.Text = WarningBadgeGlyph;
                    break;
                case GameNoticeKind.Confirmation:
                    BadgeBorder.Background = (Brush)FindResource("BrushSubmitButtonBackground");
                    BadgeGlyphTextBlock.Foreground = (Brush)FindResource("BrushDarkText");
                    BadgeGlyphTextBlock.Text = ConfirmationBadgeGlyph;
                    break;
                default:
                    BadgeBorder.Background = (Brush)FindResource("BrushDanger");
                    BadgeGlyphTextBlock.Foreground = (Brush)FindResource("BrushGoldAccent");
                    BadgeGlyphTextBlock.Text = ErrorBadgeGlyph;
                    break;
            }
        }

        private void ApplyButtons(GameNoticeKind noticeKind, string primaryButtonText, string secondaryButtonText)
        {
            bool isConfirmation = noticeKind == GameNoticeKind.Confirmation;
            string defaultPrimary = isConfirmation ? DefaultYesButtonText : DefaultAcceptButtonText;

            AcceptButton.Content = string.IsNullOrWhiteSpace(primaryButtonText) ? defaultPrimary : primaryButtonText;

            if (isConfirmation || !string.IsNullOrWhiteSpace(secondaryButtonText))
            {
                SecondaryButton.Content = string.IsNullOrWhiteSpace(secondaryButtonText)
                    ? DefaultNoButtonText
                    : secondaryButtonText;
                SecondaryButton.Visibility = Visibility.Visible;
            }
            else
            {
                SecondaryButton.Visibility = Visibility.Collapsed;
            }
        }

        private static string ResolveDefaultTitle(GameNoticeKind noticeKind)
        {
            switch (noticeKind)
            {
                case GameNoticeKind.Information:
                    return DefaultInformationTitle;
                case GameNoticeKind.Warning:
                    return DefaultWarningTitle;
                case GameNoticeKind.Confirmation:
                    return DefaultConfirmationTitle;
                default:
                    return DefaultErrorTitle;
            }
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
