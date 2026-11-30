using System.Windows;

using View.Services;
using ViewModel.Models;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the forgot password window following the MVVM pattern.
    /// </summary>
    public partial class ForgotPassword : Window
    {
        private readonly ForgotPasswordViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="ForgotPassword"/> class with default UI services.
        /// </summary>
        public ForgotPassword()
            : this(new ForgotPasswordViewModel(ClientLoggingRuntime.CreateAccountCredentialServices()))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ForgotPassword"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        public ForgotPassword(ForgotPasswordViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;

            if (_viewModel != null)
            {
                _viewModel.RequestClose += Close;
                _viewModel.EmailSubmitted += OnEmailSubmitted;
                Closed += OnDialogClosed;
            }
        }

        /// <summary>
        /// Displays the initial email submission interface within the dialog frame.
        /// </summary>
        public void ShowInitialView()
        {
            ContentFrame.Content = null;
            ContentFrame.Visibility = Visibility.Collapsed;
            MainBorder.Visibility = Visibility.Visible;
        }

        private void OnDialogClosed(object sender, System.EventArgs e)
        {
            _viewModel.RequestClose -= Close;
            _viewModel.EmailSubmitted -= OnEmailSubmitted;
            _viewModel.Dispose();
        }

        private void OnEmailSubmitted(AccountEmailChallengeContext context)
        {
            MainBorder.Visibility = Visibility.Collapsed;
            ContentFrame.Visibility = Visibility.Visible;
            ContentFrame.Navigate(new RecoverPassword(context));
        }
    }
}
