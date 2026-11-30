using System;
using System.Windows;

using View.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Hosts credential presentation; business decisions remain in ViewModels and the server.</summary>
    public partial class EmailVerification : Window
    {
        private readonly EmailVerificationViewModel _viewModel;
        public EmailVerification(EmailVerificationViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            _viewModel.RequestClose += OnRequestClose;
            Closed += OnDialogClosed;
        }

        private void OnRequestClose()
        {
            Close();
        }

        private void OnDialogClosed(object sender, EventArgs e)
        {
            _viewModel.RequestClose -= OnRequestClose;
            _viewModel.Dispose();
        }
    }
}
