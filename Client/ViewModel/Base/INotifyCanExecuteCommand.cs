using System.Windows.Input;

namespace ViewModel.Base
{
    /// <summary>Extends <see cref="ICommand"/> with explicit CanExecute notifications without WPF coupling.</summary>
    public interface INotifyCanExecuteCommand : ICommand
    {
        void RaiseCanExecuteChanged();
    }
}
