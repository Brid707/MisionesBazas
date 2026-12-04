using System;
using System.Threading.Tasks;

using Model.GameServices;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.LobbyRooms
{
    [TestFixture]
    public sealed class TestsLobbyChatViewModel
    {
        private const string LobbyCode = "CHT14";
        private const string AccountSessionToken = "registered-session-token";
        private const string SampleMessageText = "hello crew";
        private const string SampleSenderUsername = "pilot_one";
        private const string FormattedFeedbackText = "Formatted moderation feedback";
        private const string FirstMessagePrefix = "msg_";

        private const int RegisteredUserId = 101;
        private const int ZeroCount = 0;
        private const int FirstStateVersion = 1;
        private const int SecondStateVersion = 2;
        private const int ThirdStateVersion = 3;
        private const int MaximumVisibleChatMessages = 100;
        private const int OverflowMessageCount = 105;

        private INavigationService _navigationService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private ILobbySession _lobbySession;
        private ILobbyClient _lobbyClient;
        private IChatModerationPresenter _moderationPresenter;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = RegisteredUserId,
                AccountSessionToken = AccountSessionToken
            });
            _lobbyClient = Substitute.For<ILobbyClient>();
            _lobbySession = Substitute.For<ILobbySession>();
            _lobbySession.Client.Returns(_lobbyClient);
            _lobbySession.CurrentLobby.Returns(CreateLobby(true, SecondStateVersion));
            _moderationPresenter = Substitute.For<IChatModerationPresenter>();
            _moderationPresenter.FormatChatSubmissionFeedback(Arg.Any<LobbyChatMessageSubmissionOutcome>())
                .Returns(FormattedFeedbackText);
        }

        [Test]
        public void Constructor_ChatSendingUnavailable_SetsModerationUnavailableFeedbackAndDisablesSend()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(false, SecondStateVersion));

            using LobbyChatViewModel viewModel = CreateViewModel();

            Assert.That(!viewModel.IsRegisteredAccountChatAvailable &&
                viewModel.ChatSubmissionFeedback?.ChatMessageRejectionReason ==
                ChatMessageRejectionReason.ChatModerationUnavailable, Is.True);
        }

        [Test]
        public void SendChatMessageCommand_GuestWithoutSessionToken_CannotExecute()
        {
            _userSession.CurrentUser.Returns(new UserSessionData { IdUser = RegisteredUserId });
            using LobbyChatViewModel viewModel = CreateViewModel();
            viewModel.DraftChatMessageText = SampleMessageText;

            bool canSend = viewModel.SendChatMessageCommand.CanExecute(null);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void SendChatMessageCommand_RegisteredAccountWithDraft_CanExecuteReturnsTrue()
        {
            using LobbyChatViewModel viewModel = CreateViewModel();
            viewModel.DraftChatMessageText = SampleMessageText;

            bool canSend = viewModel.SendChatMessageCommand.CanExecute(null);

            Assert.That(canSend, Is.True);
        }

        [Test]
        public void SendChatMessageCommand_AcceptedOutcome_ClearsDraftMessage()
        {
            _lobbyClient.SendLobbyChatMessageAsync(Arg.Any<LobbyChatMessageSubmission>()).Returns(
                Task.FromResult(new LobbyChatMessageSubmissionOutcome { IsChatMessageAccepted = true }));
            using LobbyChatViewModel viewModel = CreateViewModel();
            viewModel.DraftChatMessageText = SampleMessageText;

            viewModel.SendChatMessageCommand.Execute(null);

            Assert.That(viewModel.DraftChatMessageText == string.Empty &&
                viewModel.ChatSubmissionFeedbackText == FormattedFeedbackText, Is.True);
        }

        [Test]
        public void SendChatMessageCommand_NullOutcomeRetry_ReusesSameSubmissionIdAndSetsDeliveryUnknown()
        {
            Guid firstSubmissionId = Guid.Empty;
            Guid secondSubmissionId = Guid.Empty;
            _lobbyClient.SendLobbyChatMessageAsync(Arg.Any<LobbyChatMessageSubmission>()).Returns(callInfo =>
            {
                Guid currentId = callInfo.Arg<LobbyChatMessageSubmission>().ChatMessageSubmissionId;
                if (firstSubmissionId == Guid.Empty)
                {
                    firstSubmissionId = currentId;
                }
                else
                {
                    secondSubmissionId = currentId;
                }
                return Task.FromResult<LobbyChatMessageSubmissionOutcome>(null);
            });
            using LobbyChatViewModel viewModel = CreateViewModel();
            viewModel.DraftChatMessageText = SampleMessageText;
            viewModel.SendChatMessageCommand.Execute(null);

            viewModel.SendChatMessageCommand.Execute(null);

            Assert.That(firstSubmissionId != Guid.Empty && firstSubmissionId == secondSubmissionId &&
                viewModel.ChatSubmissionFeedback?.ChatMessageRejectionReason ==
                ChatMessageRejectionReason.ChatDeliveryUnknown, Is.True);
        }

        [Test]
        public void SendChatMessageCommand_OutcomeWithAccountBanNotice_ClearsSessionsNavigatesAndShowsBan()
        {
            ChatAccountBanNotice banNotice = new ChatAccountBanNotice();
            _lobbyClient.SendLobbyChatMessageAsync(Arg.Any<LobbyChatMessageSubmission>()).Returns(
                Task.FromResult(new LobbyChatMessageSubmissionOutcome { ChatAccountBanNotice = banNotice }));
            bool hasClearedLobby = false;
            bool hasClearedUser = false;
            int navigatedViewId = ZeroCount;
            bool hasShownBan = false;
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            _userSession.When(session => session.ClearSession()).Do(_ => hasClearedUser = true);
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            _moderationPresenter.When(presenter => presenter.ShowChatAccountBan(banNotice))
                .Do(_ => hasShownBan = true);
            using LobbyChatViewModel viewModel = CreateViewModel();
            viewModel.DraftChatMessageText = SampleMessageText;

            viewModel.SendChatMessageCommand.Execute(null);

            Assert.That(hasClearedLobby && hasClearedUser && navigatedViewId == ViewId.HomeScreen && hasShownBan,
                Is.True);
        }

        [Test]
        public void LobbyStateChanged_NewerVersionDisablesChat_SetsModerationUnavailableFeedback()
        {
            using LobbyChatViewModel viewModel = CreateViewModel();

            _lobbyClient.LobbyStateChanged += Raise.EventWith(
                new LobbyStateChangedEventArgs(CreateLobby(false, ThirdStateVersion)));

            Assert.That(!viewModel.IsRegisteredAccountChatAvailable &&
                viewModel.ChatSubmissionFeedback?.ChatMessageRejectionReason ==
                ChatMessageRejectionReason.ChatModerationUnavailable, Is.True);
        }

        [Test]
        public void LobbyStateChanged_NewerVersionRestoresChat_ClearsUnavailableFeedback()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(false, SecondStateVersion));
            using LobbyChatViewModel viewModel = CreateViewModel();

            _lobbyClient.LobbyStateChanged += Raise.EventWith(
                new LobbyStateChangedEventArgs(CreateLobby(true, ThirdStateVersion)));

            Assert.That(viewModel.IsRegisteredAccountChatAvailable && viewModel.ChatSubmissionFeedback == null,
                Is.True);
        }

        [Test]
        public void LobbyStateChanged_StaleVersion_IgnoresAvailabilityChange()
        {
            using LobbyChatViewModel viewModel = CreateViewModel();

            _lobbyClient.LobbyStateChanged += Raise.EventWith(
                new LobbyStateChangedEventArgs(CreateLobby(false, FirstStateVersion)));

            Assert.That(viewModel.IsRegisteredAccountChatAvailable, Is.True);
        }

        [Test]
        public void ChatMessageReceived_ExceedingMaximumVisibleMessages_EvictsOldestMessages()
        {
            using LobbyChatViewModel viewModel = CreateViewModel();

            for (int messageIndex = ZeroCount; messageIndex < OverflowMessageCount; messageIndex++)
            {
                _lobbyClient.ChatMessageReceived += Raise.EventWith(new LobbyMessageEventArgs(new LobbyMessage
                {
                    SenderUserId = RegisteredUserId,
                    SenderUsername = SampleSenderUsername,
                    Message = FirstMessagePrefix + messageIndex
                }));
            }

            Assert.That(viewModel.ChatMessages.Count, Is.EqualTo(MaximumVisibleChatMessages));
        }

        [Test]
        public void ChatAccountBanApplied_DuplicateServerEvents_AppliesBanOnlyOnce()
        {
            int banModalCount = ZeroCount;
            _moderationPresenter.When(presenter => presenter.ShowChatAccountBan(Arg.Any<ChatAccountBanNotice>()))
                .Do(_ => banModalCount++);
            using LobbyChatViewModel viewModel = CreateViewModel();
            ChatAccountBanAppliedEventArgs eventArgs = new ChatAccountBanAppliedEventArgs(new ChatAccountBanNotice());

            _lobbyClient.ChatAccountBanApplied += Raise.EventWith(eventArgs);
            _lobbyClient.ChatAccountBanApplied += Raise.EventWith(eventArgs);

            Assert.That(banModalCount, Is.EqualTo(FirstStateVersion));
        }

        [Test]
        public void Dispose_AfterDisposing_DisablesSendCommand()
        {
            LobbyChatViewModel viewModel = CreateViewModel();
            viewModel.DraftChatMessageText = SampleMessageText;

            viewModel.Dispose();

            Assert.That(viewModel.SendChatMessageCommand.CanExecute(null), Is.False);
        }

        private LobbyChatViewModel CreateViewModel()
        {
            ViewModelNavigationLogging navigationLogging = new ViewModelNavigationLogging(_navigationService, _logger)
            {
                UserSession = _userSession
            };
            return new LobbyChatViewModel(navigationLogging, _lobbySession, _moderationPresenter);
        }

        private static Model.GameServices.Lobby CreateLobby(bool isChatSendingAvailable, long stateVersion)
        {
            return new Model.GameServices.Lobby
            {
                LobbyCode = LobbyCode,
                IsChatSendingAvailable = isChatSendingAvailable,
                StateVersion = stateVersion
            };
        }
    }
}
