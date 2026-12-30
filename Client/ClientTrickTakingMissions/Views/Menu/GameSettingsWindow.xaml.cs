using System.Windows;
using System.Windows.Input;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for configuring match rules and game settings.
    /// Acts as a modal dialog that returns confirmation to the parent view.
    /// </summary>
    public partial class GameSettingsWindow : Window
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GameSettingsWindow"/> class.
        /// </summary>
        /// <param name="viewModel">The injected game settings ViewModel.</param>
        public GameSettingsWindow(GameSettingsViewModel viewModel)
        {
            InitializeComponent();
            viewModel.RequestClose += OnRequestClose;
            DataContext = viewModel;
        }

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
