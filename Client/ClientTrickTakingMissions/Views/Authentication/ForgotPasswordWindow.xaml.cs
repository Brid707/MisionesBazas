using System;
using System.Windows;
using View.Services;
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
        /// Initializes a new instance of the <see cref="ForgotPasswordWindow"/> class with default UI services.
        /// </summary>
        public ForgotPasswordWindow()
            : this(new ForgotPasswordViewModel(new WpfDialogService()))
        {
        }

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
                _viewModel.RequestClose += (sender, e) => Close();
                _viewModel.EmailSubmitted += OnEmailSubmitted;
            }
        }

        /// <summary>
        /// Displays the initial email submission interface within the dialog frame.
        /// </summary>
        public void ShowInitialView()
        {
            ContentFrame.Content = null;
            _viewModel?.ShowInitialStep();
        }

        private void OnEmailSubmitted(object sender, EmailSubmittedEventArgs e)
        {
            ContentFrame.Navigate(new RecoverPasswordPage(e.Email));
        }
    }
}
