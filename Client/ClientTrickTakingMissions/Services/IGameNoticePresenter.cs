using View.Views;

namespace View.Services
{
    /// <summary>
    /// Presents themed modal notice dialogs on the application UI thread.
    /// </summary>
    public interface IGameNoticePresenter
    {
        /// <summary>
        /// Displays a modal notice dialog described by <paramref name="options"/>.
        /// </summary>
        /// <param name="options">The content, icon tone, and button labels to display.</param>
        /// <returns><see langword="true"/> when accepted; otherwise <see langword="false"/>.</returns>
        bool IsNoticeAccepted(GameNoticeOptions options);
    }
}
