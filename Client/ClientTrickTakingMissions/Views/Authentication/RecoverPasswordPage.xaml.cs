using System;
using System.Windows;
using System.Windows.Controls;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Hosts the shared verification presentation and releases its timer on navigation away.</summary>
    public partial class RecoverPasswordPage : Page
    {
        private readonly RecoverPasswordViewModel _viewModel;

        public RecoverPasswordPage(RecoverPasswordViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
            Unloaded += OnPageUnloaded;
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Window.GetWindow(this)?.Close();
        }

        private void OnPageUnloaded(object sender, RoutedEventArgs e)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
            _viewModel.Dispose();
        }
    }
}
