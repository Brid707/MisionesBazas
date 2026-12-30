using View.Services;
using View.Views;

namespace Client.View.Tests.Localization
{
    internal sealed class RecordingGameNoticePresenter : IGameNoticePresenter
    {
        public GameNoticeOptions LastOptions { get; private set; }

        public bool IsNextNoticeAccepted { get; set; }

        public bool IsNoticeAccepted(GameNoticeOptions options)
        {
            LastOptions = options;
            return IsNextNoticeAccepted;
        }
    }
}
