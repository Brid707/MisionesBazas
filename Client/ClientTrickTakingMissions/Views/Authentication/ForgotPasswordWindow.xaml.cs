using System;
using System.Windows;
using View.Composition;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the forgot password window following the MVVM pattern.
    /// </summary>
    public partial class ForgotPasswordWindow : Window
    {
        private readonly ForgotPasswordViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="ForgotPasswordWindow"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        public ForgotPasswordWindow(ForgotPasswordViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;

            if (_viewModel != null)
            {
                _viewModel.CloseRequested += OnCloseRequested;
                _viewModel.EmailSubmitted += OnEmailSubmitted;
                Closed += OnDialogClosed;
            }
        }

        private void OnDialogClosed(object sender, EventArgs e)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
            _viewModel.EmailSubmitted -= OnEmailSubmitted;
            _viewModel.Dispose();
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
        }

        private void OnEmailSubmitted(object sender, EmailSubmittedEventArgs e)
        {
            if (ClientCompositionRoot.Current != null)
            {
                ContentFrame.Navigate(ClientCompositionRoot.Current.CreateRecoverPasswordPage(e.ChallengeContext));
            }
        }
    }
}
