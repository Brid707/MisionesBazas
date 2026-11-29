using System;

namespace ViewModel.Services
{
    /// <summary>
    /// Carries the dialog confirmation outcome when a modal ViewModel requests closure.
    /// </summary>
    public sealed class DialogResultEventArgs : EventArgs
    {
        public DialogResultEventArgs(bool isConfirmed)
        {
            IsConfirmed = isConfirmed;
        }

        public bool IsConfirmed { get; }
    }
}
