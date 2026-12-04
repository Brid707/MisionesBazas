using System.Windows;
using System.Windows.Controls;

using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the primary game menu view following the MVVM pattern.
    /// </summary>
    public partial class GameMenuPage : Page
    {
        private readonly GameMenuViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameMenuPage"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        public GameMenuPage(GameMenuViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;
            Loaded += OnGameMenuLoaded;
            Unloaded += OnGameMenuUnloaded;
        }

        private void OnGameMenuLoaded(object sender, RoutedEventArgs e)
        {
            _viewModel.Activate();
        }

        private void OnGameMenuUnloaded(object sender, RoutedEventArgs e)
        {
            _viewModel.Deactivate();
        }
    }
}
