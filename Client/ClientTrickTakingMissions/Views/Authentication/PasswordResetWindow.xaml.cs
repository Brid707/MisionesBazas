using System;
using System.Windows;
using System.Windows.Input;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Hosts credential presentation; business decisions remain in ViewModels and the server.</summary>
    public partial class PasswordResetWindow : Window
    {
        private readonly PasswordResetViewModel _viewModel;

        public PasswordResetWindow(PasswordResetViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
            Closed += OnDialogClosed;
            Closing += OnDialogClosing;
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
        }

        private void OnDialogClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = _viewModel.IsBusy;
        }

        private void OnDialogClosed(object sender, EventArgs e)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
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
