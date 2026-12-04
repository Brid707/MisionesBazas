using System.Windows;
using System.Windows.Controls;

using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the game match board view.
    /// </summary>
    public partial class GameMatchPage : Page
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GameMatchPage"/> class.
        /// </summary>
        /// <param name="viewModel">The injected game match ViewModel.</param>
        public GameMatchPage(GameMatchViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Unloaded += OnGameMatchUnloaded;
        }

        private void OnGameMatchUnloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is GameMatchViewModel matchViewModel)
            {
                matchViewModel.Dispose();
            }
        }
    }
}
