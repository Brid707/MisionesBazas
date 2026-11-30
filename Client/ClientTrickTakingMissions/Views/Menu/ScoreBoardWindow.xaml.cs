using System.Windows;
using Model.Services;
using View.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for displaying leaderboard and user experience rankings following the MVVM pattern.
    /// </summary>
    public partial class ScoreBoardWindow : Window
    {
        private readonly ScoreBoardViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardWindow"/> class with default ViewModel.
        /// </summary>
        public ScoreBoardWindow()
            : this(new ScoreBoardViewModel(
                new PlayerProfileClient(ClientLoggingRuntime.CreateLogger<PlayerProfileClient>())))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScoreBoardWindow"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this dialog.</param>
        public ScoreBoardWindow(ScoreBoardViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;

            if (_viewModel != null)
            {
                _viewModel.RequestClose += (sender, e) => Close();
                Loaded += (_, __) => _viewModel.LoadLeaderboardCommand.Execute(null);
            }
        }
    }
}
