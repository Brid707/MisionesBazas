using Model.GameServices;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Properties.Langs;
using View.Views;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>Displays the server-applied account restriction in the selected interface language.</summary>
    public sealed class ChatModerationPresenter : IChatModerationPresenter
    {
        private const string LogAccountBanNoticeShown = "Displayed chat account ban notice ({BanType}).";

        private readonly ILoggerService _logger;
        private readonly IGameNoticePresenter _noticePresenter;

        public ChatModerationPresenter(ILoggerService logger, IGameNoticePresenter noticePresenter)
        {
            _logger = logger;
            _noticePresenter = noticePresenter;
        }

        public string FormatChatSubmissionFeedback(LobbyChatMessageSubmissionOutcome chatMessageSubmissionOutcome)
        {
            return ChatModerationTextFormatter.FormatSubmissionFeedback(chatMessageSubmissionOutcome);
        }

        public string FormatAccountBan(ChatAccountBanNotice chatAccountBanNotice)
        {
            return ChatModerationTextFormatter.FormatAccountBan(chatAccountBanNotice);
        }

        public void ShowChatAccountBan(ChatAccountBanNotice chatAccountBanNotice)
        {
            _logger.Warning(LogAccountBanNoticeShown, chatAccountBanNotice?.ChatAccountBanType);
            var options = new GameNoticeOptions
            {
                Title = Resources.Chat_Section_Title,
                Message = ChatModerationTextFormatter.FormatAccountBan(chatAccountBanNotice),
                NoticeKind = GameNoticeKind.Blocked
            };
            _noticePresenter.IsNoticeAccepted(options);
        }
    }
}
