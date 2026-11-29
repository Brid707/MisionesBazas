using System;
using System.ComponentModel;
using System.Windows;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Services;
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
        public MainWindow()
        {
            InitializeComponent();
            _logger = ClientLoggingRuntime.CreateLogger<MainWindow>();
            _viewModel = new MainWindowViewModel(
                ClientLoggingRuntime.CreateLogger<MainWindowViewModel>(),
                LobbySession.Current);
            DataContext = _viewModel;
            Closing += OnMainWindowClosing;

            try
            {
                HomeScreenPage homePage = new HomeScreenPage();
                MainFrame.Navigate(homePage);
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
