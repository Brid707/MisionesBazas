using System;
using System.Windows;
using System.Windows.Input;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the game rules and guide window following the MVVM pattern.
    /// </summary>
    public partial class HowToPlayWindow : Window
    {
        private readonly HowToPlayViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="HowToPlayWindow"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this dialog.</param>
        public HowToPlayWindow(HowToPlayViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;

            if (_viewModel != null)
            {
                _viewModel.CloseRequested += OnCloseRequested;
            }
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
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
