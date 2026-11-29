using System.Windows.Controls;
using View.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the initial home screen view following the MVVM pattern.
    /// </summary>
    public partial class HomeScreenPage : Page
    {
        private readonly HomeScreenViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="HomeScreenPage"/> class with default UI services.
        /// </summary>
        public HomeScreenPage()
            : this(new HomeScreenViewModel(
                new WpfNavigationService(),
                ClientLoggingRuntime.CreateLogger<HomeScreenViewModel>()))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HomeScreenPage"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        public HomeScreenPage(HomeScreenViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;
        }
    }
}
