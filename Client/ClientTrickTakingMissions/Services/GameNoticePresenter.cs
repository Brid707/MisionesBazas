using System.Windows;
using View.Views;

namespace View.Services
{
    /// <summary>
    /// WPF implementation of <see cref="IGameNoticePresenter"/> using <see cref="GameNoticeDialogWindow"/>.
    /// </summary>
    public sealed class GameNoticePresenter : IGameNoticePresenter
    {
        public bool IsNoticeAccepted(GameNoticeOptions options)
        {
            bool isAccepted = false;
            Application application = Application.Current;
            if (application?.Dispatcher != null && !application.Dispatcher.HasShutdownStarted &&
                !application.Dispatcher.HasShutdownFinished)
            {
                isAccepted = application.Dispatcher.Invoke(() => IsDialogAccepted(options));
            }

            return isAccepted;
        }

        private static bool IsDialogAccepted(GameNoticeOptions options)
        {
            var dialog = new GameNoticeDialogWindow(options);
            return ModalDialogPresenter.ShowDialogWithActiveOwner(dialog) == true;
        }
    }
}
