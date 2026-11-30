using System;
using System.Windows;
using System.Windows.Controls;

using Model.AccountCredentialService;
using View.Services;
using ViewModel.Models;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Hosts the shared verification presentation and releases its timer on navigation away.</summary>
    public partial class RecoverPasswordPage : Page
    {
        private readonly RecoverPasswordViewModel _viewModel;
        public RecoverPasswordPage() : this(new AccountEmailChallengeContext(new AccountCredentialNotice(),
            string.Empty, false))
        {
        }

        public RecoverPasswordPage(AccountEmailChallengeContext context)
        {
            InitializeComponent();
            _viewModel = new RecoverPasswordViewModel(ClientLoggingRuntime.CreateAccountCredentialServices(), context);
            DataContext = _viewModel;
            _viewModel.RequestClose += OnRequestClose;
            Unloaded += OnPageUnloaded;
        }

        private void OnRequestClose()
        {
            Window.GetWindow(this)?.Close();
        }

        private void OnPageUnloaded(object sender, RoutedEventArgs e)
        {
            _viewModel.RequestClose -= OnRequestClose;
            _viewModel.Dispose();
        }
    }
}
