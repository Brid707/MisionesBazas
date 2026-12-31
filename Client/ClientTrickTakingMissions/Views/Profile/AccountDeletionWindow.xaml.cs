using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Bridges password input and dialog lifetime; account decisions stay in the ViewModel.</summary>
    public partial class AccountDeletionWindow : Window
    {
        private readonly AccountDeletionViewModel _viewModel;

        public AccountDeletionWindow(AccountDeletionViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
            _viewModel.PasswordCleared += OnPasswordCleared;
            Closing += OnDialogClosing;
            Closed += OnDialogClosed;
        }

        private void OnCurrentPasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.CurrentPassword = ((PasswordBox)sender).Password;
        }

        private void OnPasswordCleared(object sender, EventArgs e)
        {
            CurrentPasswordBox.Clear();
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            DialogResult = true;
        }

        private void OnDialogClosing(object sender, CancelEventArgs e)
        {
            e.Cancel = _viewModel.IsBusy;
        }

        private void OnDialogClosed(object sender, EventArgs e)
        {
            CurrentPasswordBox.Clear();
            _viewModel.CloseRequested -= OnCloseRequested;
            _viewModel.PasswordCleared -= OnPasswordCleared;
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
