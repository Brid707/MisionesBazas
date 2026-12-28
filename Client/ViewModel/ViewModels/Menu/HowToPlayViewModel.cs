using System;
using System.Windows.Input;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing the game guide and rules dialog presentation.
    /// </summary>
    public sealed class HowToPlayViewModel : ViewModelBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="HowToPlayViewModel"/> class.
        /// </summary>
        public HowToPlayViewModel()
        {
            CloseCommand = new RelayCommand(ExecuteClose);
        }

        /// <summary>
        /// Occurs when the dialog requests to close.
        /// </summary>
        public event EventHandler CloseRequested;

        public ICommand CloseCommand { get; }

        private void ExecuteClose()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
