using System.Windows.Controls;
using Model.Session;
using View.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the game match lobby view.
    /// </summary>
    public partial class LobbyPage : Page
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LobbyPage"/> class.
        /// </summary>
        public LobbyPage()
        {
            InitializeComponent();

            LobbyViewModel viewModel = new LobbyViewModel(
                ClientLoggingRuntime.CreateNavigationLogging<LobbyViewModel>(),
                LobbySession.Current,
                new ChatModerationPresenter());
            Loaded += (_, __) =>
                viewModel.ConfigureProfileImages(((App)System.Windows.Application.Current).ProfileImages);
            DataContext = viewModel;
            viewModel.CurrentPlayerKicked += OnCurrentPlayerKicked;
            Unloaded += OnLobbyUnloaded;
        }
        private void OnPlayerActionsButtonClick(object sender, System.Windows.RoutedEventArgs e)
        {
            if (sender is Button playerActionsButton && playerActionsButton.ContextMenu != null)
            {
                playerActionsButton.ContextMenu.PlacementTarget = playerActionsButton;
                playerActionsButton.ContextMenu.IsOpen = true;
            }
        }

        private void OnCurrentPlayerKicked(object sender, System.EventArgs e)
        {
            System.Windows.MessageBox.Show(Properties.Langs.Resources.Lobby_KickedNotice,
                Properties.Langs.Resources.Lobby_PlayerActions,
                System.Windows.MessageBoxButton.OK);
        }

        private void OnLobbyUnloaded(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is LobbyViewModel lobbyViewModel)
            {
                lobbyViewModel.CurrentPlayerKicked -= OnCurrentPlayerKicked;
                lobbyViewModel.Dispose();
            }
        }
    }
}
