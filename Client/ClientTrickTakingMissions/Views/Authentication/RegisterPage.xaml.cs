using System.Windows.Controls;
using System.Windows;

using Model.Services;
using View.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for user account registration view following the MVVM pattern.
    /// </summary>
    public partial class RegisterPage : Page
    {
        private readonly RegisterViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="RegisterPage"/> class with default UI services.
        /// </summary>
        public RegisterPage()
            : this(new RegisterViewModel(ClientLoggingRuntime.CreateUiServices<RegisterViewModel>(),
                ClientLoggingRuntime.CreateAccountCredentialServices()))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RegisterPage"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        public RegisterPage(RegisterViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.PropertyChanged += OnModelPropertyChanged;
            Unloaded += OnPageUnloaded;
        }

        private void OnPageUnloaded(object sender, RoutedEventArgs e)
        {
            _viewModel.Dispose();
            _viewModel.PropertyChanged -= OnModelPropertyChanged;
            PasswordBox.Clear();
            ConfirmPasswordBox.Clear();
        }

        private void OnModelPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(_viewModel.Password) && string.IsNullOrEmpty(_viewModel.Password))
            {
                PasswordBox.Clear();
            }
            if (e.PropertyName == nameof(_viewModel.PasswordConfirm) &&
                string.IsNullOrEmpty(_viewModel.PasswordConfirm))
            {
                ConfirmPasswordBox.Clear();
            }
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.Password = PasswordBox.Password;
            }
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.PasswordConfirm = ConfirmPasswordBox.Password;
            }
        }
    }
}
