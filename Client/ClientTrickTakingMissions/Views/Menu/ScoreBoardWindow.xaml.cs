using System;
using System.Windows;
using System.Windows.Input;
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
                _viewModel.CloseRequested += OnCloseRequested;
                Loaded += (_, __) => _viewModel.LoadLeaderboardCommand.Execute(null);
                Closed += OnScoreBoardClosed;
            }
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
        }

        private void OnScoreBoardClosed(object sender, EventArgs e)
        {
            _viewModel.Dispose();
        }

        private void OnWindowMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
