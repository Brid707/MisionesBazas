using View.Views;

namespace View.Services
{
    /// <summary>
    /// Associates a localized dialog title key with the icon tone for a mapped message code.
    /// </summary>
    internal sealed class GameNoticeContext
    {
        public GameNoticeContext(string titleKey, GameNoticeKind noticeKind)
        {
            TitleKey = titleKey;
            NoticeKind = noticeKind;
        }

        public string TitleKey { get; }

        public GameNoticeKind NoticeKind { get; }
    }
}
