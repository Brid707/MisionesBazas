using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the main desktop host application window.
    /// </summary>
    public partial class MainWindow : Window
    {
        private const string LogHomeNavigationFailure = "Failed to navigate to initial HomeScreen view.";

        private readonly ILoggerService _logger;
        private readonly MainWindowViewModel _viewModel;
        private bool _isShutdownDisconnectCompleted;
        private bool _isClosingInProgress;

        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow"/> class.
        /// </summary>
        /// <param name="viewModel">The injected main window ViewModel.</param>
        /// <param name="initialPage">The initial page resolved by the composition root.</param>
        /// <param name="logger">The logger used to record startup navigation failures.</param>
        public MainWindow(MainWindowViewModel viewModel, Page initialPage, ILoggerService logger)
        {
            InitializeComponent();
            _logger = logger;
            _viewModel = viewModel;
            DataContext = _viewModel;
            Closing += OnMainWindowClosing;

            try
            {
                MainFrame.Navigate(initialPage);
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, LogHomeNavigationFailure);
            }
        }

        private async void OnMainWindowClosing(object sender, CancelEventArgs e)
        {
            if (!_isShutdownDisconnectCompleted && _viewModel.HasPendingLobbyDisconnect)
            {
                e.Cancel = true;

                if (!_isClosingInProgress)
                {
                    _isClosingInProgress = true;
                    await _viewModel.LeaveActiveLobbyBeforeCloseAsync();
                    _isShutdownDisconnectCompleted = true;
                    _isClosingInProgress = false;
                    Close();
                }
            }
        }
    }
}
