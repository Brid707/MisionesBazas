using System.Windows;
using System.Windows.Controls;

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
        /// <param name="viewModel">The injected lobby ViewModel.</param>
        public LobbyPage(LobbyViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Unloaded += OnLobbyUnloaded;
        }

        private void OnPlayerActionsButtonClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button playerActionsButton && playerActionsButton.ContextMenu != null)
            {
                playerActionsButton.ContextMenu.PlacementTarget = playerActionsButton;
                playerActionsButton.ContextMenu.IsOpen = true;
            }
        }

        private void OnLobbyUnloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is LobbyViewModel lobbyViewModel)
            {
                lobbyViewModel.Dispose();
            }
        }
    }
}
