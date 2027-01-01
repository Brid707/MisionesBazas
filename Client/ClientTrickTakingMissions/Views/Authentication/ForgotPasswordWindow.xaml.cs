using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using View.Services;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the forgot password window following the MVVM pattern.
    /// </summary>
    public partial class ForgotPasswordWindow : Window
    {
        private const string RecoveryNavigationFailureMessage = "The recovery page navigation was canceled.";
        private readonly ForgotPasswordViewModel _viewModel;
        private readonly Func<AccountEmailChallengeContext, Page> _createRecoveryPage;
        private IDisposable _recoveryPageModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="ForgotPasswordWindow"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        /// <param name="createRecoveryPage">Factory of the page shown once a recovery code is issued.</param>
        public ForgotPasswordWindow(ForgotPasswordViewModel viewModel,
            Func<AccountEmailChallengeContext, Page> createRecoveryPage)
        {
            InitializeComponent();

            _viewModel = viewModel;
            _createRecoveryPage = createRecoveryPage;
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
            _recoveryPageModel?.Dispose();
            _recoveryPageModel = null;
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
        }

        private void OnEmailSubmitted(object sender, EmailSubmittedEventArgs e)
        {
            Page recoveryPage = null;
            bool hasNavigated = false;
            try
            {
                hasNavigated = AccountCredentialPresentationBoundary.Execute(() =>
                {
                    recoveryPage = _createRecoveryPage(e.ChallengeContext);
                    if (recoveryPage == null)
                    {
                        throw new InvalidOperationException(RecoveryNavigationFailureMessage);
                    }
                    _recoveryPageModel = recoveryPage.DataContext as IDisposable;
                    return ContentFrame.Navigate(recoveryPage);
                });
                if (!hasNavigated)
                {
                    throw new AccountCredentialDialogException(RecoveryNavigationFailureMessage);
                }
            }
            finally
            {
                if (!hasNavigated && recoveryPage?.DataContext is IDisposable recoveryModel)
                {
                    recoveryModel.Dispose();
                    _recoveryPageModel = null;
                }
            }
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
