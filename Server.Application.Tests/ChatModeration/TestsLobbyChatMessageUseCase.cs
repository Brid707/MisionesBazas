using System;
using System.Text.RegularExpressions;

using Application;
using Application.Models;
using Application.Ports;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.ChatModeration
{
    [TestFixture]
    public sealed class TestsLobbyChatMessageUseCase
    {
        private const int ZeroUserId = 0;
        private const int NegativeUserId = -2;
        private const int AccountUserId = 31;
        private const int LengthOverflowDelta = 1;
        private const int OneHourOffset = 1;
        private const int OnePointBelowThreshold =
            ChatInfractionRules.ChatInfractionPointThreshold - ChatInfractionRules.ProfaneChatMessageInfractionPoints;
        private const int ExpectedRemainingAfterOneProfanity =
            ChatInfractionRules.ChatInfractionPointThreshold - ChatInfractionRules.ProfaneChatMessageInfractionPoints;
        private const char MessageFillChar = 'a';

        private const string CultureEnglish = "en-US";
        private const string LobbyCode = "AB3K9";
        private const string LowercasePaddedLobbyCode = "  ab3k9  ";
        private const string EmptyText = "";
        private const string WhitespaceText = "   ";
        private const string CleanMessage = "Listo para la siguiente misión";
        private const string ProfanityExpression = "badword";
        private const string ThreatExpression = "menace";
        private const string ProfaneMessage = "hola badword amigo";
        private const string ExpectedCensoredProfaneMessage = "hola *** amigo";
        private const string ThreatMessage = "menace";
        private const string PersistenceFailureMessage = "Simulated persistence error.";

        private static readonly DateTime ReferenceUtc = new DateTime(2026, 12, 3, 22, 0, 0, DateTimeKind.Utc);
        private static readonly Guid SubmissionId = new Guid("11111111-2222-3333-4444-555555555555");

        private IChatInfractionRepository _infractionRepository;
        private IChatInfractionTransactionContext _transactionContext;
        private ILoggerService _logger;
        private LobbyChatMessageUseCase _useCase;

        [SetUp]
        public void SetUp()
        {
            _infractionRepository = Substitute.For<IChatInfractionRepository>();
            _transactionContext = Substitute.For<IChatInfractionTransactionContext>();
            _logger = Substitute.For<ILoggerService>();
            _transactionContext.GetCurrentUtcTime().Returns(ReferenceUtc);
            _transactionContext.LoadAccountState(AccountUserId).Returns(new ChatAccountInfractionState());
            _transactionContext.FindPreviousSubmission(Arg.Any<ChatInfractionSubmission>())
                .Returns(new ChatInfractionRecord());
            _infractionRepository.ExecuteUnderAccountLock(AccountUserId,
                Arg.Any<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>())
                .Returns(callInfo => callInfo.Arg<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>()(
                    _transactionContext));
            _useCase = new LobbyChatMessageUseCase(CreateAvailablePreparation(), _infractionRepository, _logger);
        }

        [Test]
        public void IsChatSendingAvailable_AvailableModerator_ReturnsTrue()
        {
            LobbyChatMessageUseCase useCase = _useCase;

            bool isAvailable = useCase.IsChatSendingAvailable;

            Assert.That(isAvailable, Is.True);
        }

        [Test]
        public void IsChatSendingAvailable_NullModerator_ReturnsFalse()
        {
            LobbyChatMessageUseCase unavailableUseCase = new LobbyChatMessageUseCase(new ChatModerationPreparation(),
                _infractionRepository, _logger);

            bool isAvailable = unavailableUseCase.IsChatSendingAvailable;

            Assert.That(isAvailable, Is.False);
        }

        [Test]
        public void ProcessChatMessage_ModerationUnavailable_ReturnsChatModerationUnavailableReason()
        {
            LobbyChatMessageUseCase unavailableUseCase = new LobbyChatMessageUseCase(new ChatModerationPreparation(),
                _infractionRepository, _logger);

            LobbyChatMessageProcessing processing = unavailableUseCase.ProcessChatMessage(
                CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatModerationUnavailable));
        }

        [Test]
        public void ProcessChatMessage_NullSubmission_ReturnsInvalidChatMessageReason()
        {
            AuthenticatedChatMessageSubmission submission = null;

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.InvalidChatMessage));
        }

        [TestCase(ZeroUserId)]
        [TestCase(NegativeUserId)]
        public void ProcessChatMessage_NonPositiveAccountUserId_ReturnsInvalidChatMessageReason(int invalidUserId)
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(CleanMessage,
                accountUserId: invalidUserId);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.InvalidChatMessage));
        }

        [Test]
        public void ProcessChatMessage_EmptySubmissionGuid_ReturnsInvalidChatMessageReason()
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(CleanMessage, submissionId: Guid.Empty);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.InvalidChatMessage));
        }

        [TestCase(null)]
        [TestCase(EmptyText)]
        [TestCase(WhitespaceText)]
        public void ProcessChatMessage_BlankMessageText_ReturnsInvalidChatMessageReason(string blankMessage)
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(blankMessage);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.InvalidChatMessage));
        }

        [Test]
        public void ProcessChatMessage_ExceedingMaximumMessageLength_ReturnsInvalidChatMessageReason()
        {
            string oversizedMessage = new string(MessageFillChar,
                ChatInfractionRules.MaximumChatMessageLength + LengthOverflowDelta);
            AuthenticatedChatMessageSubmission submission = CreateSubmission(oversizedMessage);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.InvalidChatMessage));
        }

        [Test]
        public void ProcessChatMessage_CleanMessage_AllowsMessagePublication()
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(CleanMessage);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.CanPublishChatMessage, Is.True);
        }

        [Test]
        public void ProcessChatMessage_CleanMessage_PreservesOriginalMessageText()
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(CleanMessage);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.CensoredChatMessageText, Is.EqualTo(CleanMessage));
        }

        [Test]
        public void ProcessChatMessage_CleanMessage_OmitsOriginalTextFromPersistedSubmission()
        {
            ChatInfractionSubmission persistedSubmission = null;
            _transactionContext.When(context => context.SaveSubmission(Arg.Any<ChatInfractionSubmission>(),
                Arg.Any<ChatInfractionRecord>()))
                .Do(callInfo => persistedSubmission = callInfo.Arg<ChatInfractionSubmission>());

            _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(persistedSubmission.OriginalChatMessageText, Is.Null);
        }

        [Test]
        public void ProcessChatMessage_CleanMessage_DoesNotSaveSanctionAudit()
        {
            bool hasSavedSanctionAudit = false;
            _transactionContext.When(context => context.SaveSanctionAudit(Arg.Any<ChatInfractionSubmission>(),
                Arg.Any<ChatInfractionRecord>())).Do(_ => hasSavedSanctionAudit = true);

            _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(hasSavedSanctionAudit, Is.False);
        }

        [Test]
        public void ProcessChatMessage_ProfaneMessageBelowThreshold_MasksProhibitedWord()
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(ProfaneMessage);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.CensoredChatMessageText, Is.EqualTo(ExpectedCensoredProfaneMessage));
        }

        [Test]
        public void ProcessChatMessage_ProfaneMessageBelowThreshold_RecordsRemainingPointsBeforeBan()
        {
            AuthenticatedChatMessageSubmission submission = CreateSubmission(ProfaneMessage);

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(submission);

            Assert.That(processing.RecordedChatInfraction.RemainingChatInfractionPointsBeforeBan,
                Is.EqualTo(ExpectedRemainingAfterOneProfanity));
        }

        [Test]
        public void ProcessChatMessage_ProfaneMessageBelowThreshold_SavesSanctionAudit()
        {
            bool hasSavedSanctionAudit = false;
            _transactionContext.When(context => context.SaveSanctionAudit(Arg.Any<ChatInfractionSubmission>(),
                Arg.Any<ChatInfractionRecord>())).Do(_ => hasSavedSanctionAudit = true);

            _useCase.ProcessChatMessage(CreateSubmission(ProfaneMessage));

            Assert.That(hasSavedSanctionAudit, Is.True);
        }

        [Test]
        public void ProcessChatMessage_RepeatedSubmission_DisablesRepublishing()
        {
            _transactionContext.FindPreviousSubmission(Arg.Any<ChatInfractionSubmission>())
                .Returns(new ChatInfractionRecord { IsRepeatedChatMessageSubmission = true });

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.CanPublishChatMessage, Is.False);
        }

        [Test]
        public void ProcessChatMessage_RepeatedSubmission_DoesNotSaveDuplicateSubmission()
        {
            bool hasSavedSubmission = false;
            _transactionContext.FindPreviousSubmission(Arg.Any<ChatInfractionSubmission>())
                .Returns(new ChatInfractionRecord { IsRepeatedChatMessageSubmission = true });
            _transactionContext.When(context => context.SaveSubmission(Arg.Any<ChatInfractionSubmission>(),
                Arg.Any<ChatInfractionRecord>())).Do(_ => hasSavedSubmission = true);

            _useCase.ProcessChatMessage(CreateSubmission(ProfaneMessage));

            Assert.That(hasSavedSubmission, Is.False);
        }

        [Test]
        public void ProcessChatMessage_ConflictingMessageIdentifier_ReturnsConflictingIdentifierReason()
        {
            _transactionContext.FindPreviousSubmission(Arg.Any<ChatInfractionSubmission>())
                .Returns(new ChatInfractionRecord { HasConflictingChatMessageIdentifier = true });

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ConflictingChatMessageIdentifier));
        }

        [Test]
        public void ProcessChatMessage_ActiveTemporaryBan_ReturnsChatAccountBannedReason()
        {
            _transactionContext.LoadAccountState(AccountUserId).Returns(new ChatAccountInfractionState
            {
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddHours(OneHourOffset)
            });

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatAccountBanned));
        }

        [Test]
        public void ProcessChatMessage_ExpiredTemporaryBanWithCleanMessage_ResetsCycleAndAllowsPublication()
        {
            _transactionContext.LoadAccountState(AccountUserId).Returns(new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ChatInfractionRules.ChatInfractionPointThreshold,
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddHours(-OneHourOffset)
            });

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.CanPublishChatMessage, Is.True);
        }

        [Test]
        public void ProcessChatMessage_MessageTriggeringPermanentBan_BlocksAccountEmail()
        {
            int blockedUserId = ZeroUserId;
            _transactionContext.LoadAccountState(AccountUserId).Returns(new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = OnePointBelowThreshold,
                PreviousTemporaryChatBanCount = ChatInfractionRules.TemporaryChatBanLimit
            });
            _transactionContext.When(context => context.BlockAccountEmail(Arg.Any<int>()))
                .Do(callInfo => blockedUserId = callInfo.Arg<int>());

            _useCase.ProcessChatMessage(CreateSubmission(ThreatMessage));

            Assert.That(blockedUserId, Is.EqualTo(AccountUserId));
        }

        [Test]
        public void ProcessChatMessage_MessageTriggeringPermanentBan_ReturnsChatAccountBannedReason()
        {
            _transactionContext.LoadAccountState(AccountUserId).Returns(new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = OnePointBelowThreshold,
                PreviousTemporaryChatBanCount = ChatInfractionRules.TemporaryChatBanLimit
            });

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(ThreatMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatAccountBanned));
        }

        [Test]
        public void ProcessChatMessage_NormalizedLobbyCodeVariants_ProduceIdenticalContentDigest()
        {
            string firstDigest = null;
            string secondDigest = null;
            _transactionContext.When(context => context.FindPreviousSubmission(Arg.Any<ChatInfractionSubmission>()))
                .Do(callInfo =>
                {
                    string digest = callInfo.Arg<ChatInfractionSubmission>().ChatMessageContentDigest;
                    if (firstDigest == null)
                    {
                        firstDigest = digest;
                    }
                    else
                    {
                        secondDigest = digest;
                    }
                });

            _useCase.ProcessChatMessage(CreateSubmission(CleanMessage, lobbyCode: LobbyCode));
            _useCase.ProcessChatMessage(CreateSubmission(CleanMessage, lobbyCode: LowercasePaddedLobbyCode));

            Assert.That(secondDigest, Is.EqualTo(firstDigest));
        }

        [Test]
        public void ProcessChatMessage_RepositoryThrowsPersistenceException_ReturnsChatModerationUnavailable()
        {
            _infractionRepository.When(repository => repository.ExecuteUnderAccountLock(AccountUserId,
                Arg.Any<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>()))
                .Throw(new ChatModerationPersistenceException(PersistenceFailureMessage, null));

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatModerationUnavailable));
        }

        [Test]
        public void ProcessChatMessage_RepositoryThrowsInvalidOperationException_ReturnsChatModerationUnavailable()
        {
            _infractionRepository.When(repository => repository.ExecuteUnderAccountLock(AccountUserId,
                Arg.Any<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>()))
                .Throw(new InvalidOperationException(PersistenceFailureMessage));

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatModerationUnavailable));
        }

        [Test]
        public void ProcessChatMessage_RepositoryThrowsRegexTimeoutException_ReturnsChatModerationUnavailable()
        {
            _infractionRepository.When(repository => repository.ExecuteUnderAccountLock(AccountUserId,
                Arg.Any<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>()))
                .Throw(new RegexMatchTimeoutException());

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatModerationUnavailable));
        }

        [Test]
        public void ProcessChatMessage_RepositoryThrowsTimeoutException_ReturnsChatModerationUnavailable()
        {
            _infractionRepository.When(repository => repository.ExecuteUnderAccountLock(AccountUserId,
                Arg.Any<Func<IChatInfractionTransactionContext, ChatInfractionRecord>>()))
                .Throw(new TimeoutException(PersistenceFailureMessage));

            LobbyChatMessageProcessing processing = _useCase.ProcessChatMessage(CreateSubmission(CleanMessage));

            Assert.That(processing.ChatMessageRejectionReason,
                Is.EqualTo(ChatMessageRejectionReason.ChatModerationUnavailable));
        }

        private static ChatModerationPreparation CreateAvailablePreparation()
        {
            ProhibitedChatExpression[] expressions =
            {
                new ProhibitedChatExpression
                {
                    ExpressionText = ProfanityExpression,
                    ExpressionCultureName = CultureEnglish,
                    InfractionCategory = ChatInfractionCategory.Profanity,
                    CanMatchObfuscatedLetters = true
                },
                new ProhibitedChatExpression
                {
                    ExpressionText = ThreatExpression,
                    ExpressionCultureName = CultureEnglish,
                    InfractionCategory = ChatInfractionCategory.Threat,
                    CanMatchObfuscatedLetters = false
                }
            };
            return new ChatModerationPreparation
            {
                Expressions = expressions,
                MessageModerator = new ChatMessageModerator(expressions)
            };
        }

        private static AuthenticatedChatMessageSubmission CreateSubmission(string messageText,
            int accountUserId = AccountUserId, Guid? submissionId = null, string lobbyCode = LobbyCode)
        {
            return new AuthenticatedChatMessageSubmission
            {
                AccountUserId = accountUserId,
                ChatMessageSubmissionId = submissionId ?? SubmissionId,
                LobbyCode = lobbyCode,
                OriginalChatMessageText = messageText
            };
        }
    }
}
