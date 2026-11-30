using System;
using System.Windows;

using View.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Hosts credential presentation; business decisions remain in ViewModels and the server.</summary>
    public partial class ChangePasswordWindow : Window
    {
        private readonly ChangePasswordViewModel _viewModel;
        public ChangePasswordWindow() : this(new ChangePasswordViewModel(
            ClientLoggingRuntime.CreateAccountCredentialServices()))
        {
        }

        public ChangePasswordWindow(ChangePasswordViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            _viewModel.RequestClose += OnRequestClose;
            Closed += OnDialogClosed;
            Closing += OnDialogClosing;
        }

        private void OnRequestClose()
        {
            Close();
        }

        private void OnDialogClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = _viewModel.IsBusy;
        }

        private void OnDialogClosed(object sender, EventArgs e)
        {
            _viewModel.RequestClose -= OnRequestClose;
            _viewModel.Dispose();
        }
    }
}
