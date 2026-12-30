using System.Windows;
using System.Windows.Input;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for entering an invitation game code to join a match.
    /// </summary>
    public partial class EnterGameCodeWindow : Window
    {
        private readonly EnterGameCodeViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="EnterGameCodeWindow"/> class.
        /// </summary>
        /// <param name="viewModel">The injected enter game code ViewModel.</param>
        public EnterGameCodeWindow(EnterGameCodeViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            _viewModel.RequestClose += OnRequestClose;
            DataContext = _viewModel;
        }

        /// <summary>
        /// Gets the trimmed code string entered by the user.
        /// </summary>
        public string GameCode => _viewModel?.NormalizedGameCode ?? string.Empty;

        private void OnRequestClose(object sender, DialogResultEventArgs e)
        {
            DialogResult = e.IsConfirmed;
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
