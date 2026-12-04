using System;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.ChatModeration
{
    [TestFixture]
    public sealed class TestsChatModerationStartup
    {
        private const string FailureTypeCatalogRead = "CatalogReadFailed";
        private const string FailureTypeBackupWrite = "BackupWriteFailed";
        private const string FailureMessage = "Simulated catalog failure.";

        private IChatModerationCatalogBackup _catalogBackup;
        private ILoggerService _logger;
        private ChatModerationStartup _startup;

        [SetUp]
        public void SetUp()
        {
            _catalogBackup = Substitute.For<IChatModerationCatalogBackup>();
            _logger = Substitute.For<ILoggerService>();
            _startup = new ChatModerationStartup(_catalogBackup, _logger);
        }

        [Test]
        public void PrepareChatModeration_ValidEditableCatalog_ReturnsEditablePreparation()
        {
            ChatModerationPreparation editablePreparation = CreateAvailablePreparation();
            _catalogBackup.LoadEditableCatalog().Returns(editablePreparation);

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result, Is.SameAs(editablePreparation));
        }

        [Test]
        public void PrepareChatModeration_ValidEditableCatalog_SavesValidatedBackup()
        {
            ChatModerationPreparation savedPreparation = null;
            ChatModerationPreparation editablePreparation = CreateAvailablePreparation();
            _catalogBackup.LoadEditableCatalog().Returns(editablePreparation);
            _catalogBackup.When(backup => backup.SaveValidatedBackup(Arg.Any<ChatModerationPreparation>()))
                .Do(callInfo => savedPreparation = callInfo.Arg<ChatModerationPreparation>());

            _startup.PrepareChatModeration();

            Assert.That(savedPreparation, Is.SameAs(editablePreparation));
        }

        [Test]
        public void PrepareChatModeration_ValidEditableCatalog_DoesNotLoadValidatedBackup()
        {
            bool hasLoadedBackup = false;
            _catalogBackup.LoadEditableCatalog().Returns(CreateAvailablePreparation());
            _catalogBackup.When(backup => backup.LoadValidatedBackup()).Do(_ => hasLoadedBackup = true);

            _startup.PrepareChatModeration();

            Assert.That(hasLoadedBackup, Is.False);
        }

        [Test]
        public void PrepareChatModeration_BackupSaveThrowsCatalogException_StillReturnsAvailablePreparation()
        {
            ChatModerationPreparation editablePreparation = CreateAvailablePreparation();
            _catalogBackup.LoadEditableCatalog().Returns(editablePreparation);
            _catalogBackup.When(backup => backup.SaveValidatedBackup(editablePreparation))
                .Throw(new ChatModerationCatalogException(FailureTypeBackupWrite, FailureMessage, null));

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result.IsChatSendingAvailable, Is.True);
        }

        [Test]
        public void PrepareChatModeration_EditableThrowsCatalogException_FallsBackToValidatedBackup()
        {
            ChatModerationPreparation backupPreparation = CreateAvailablePreparation();
            _catalogBackup.When(backup => backup.LoadEditableCatalog())
                .Throw(new ChatModerationCatalogException(FailureTypeCatalogRead, FailureMessage, null));
            _catalogBackup.LoadValidatedBackup().Returns(backupPreparation);

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result, Is.SameAs(backupPreparation));
        }

        [Test]
        public void PrepareChatModeration_EditableThrowsFormatException_FallsBackToValidatedBackup()
        {
            ChatModerationPreparation backupPreparation = CreateAvailablePreparation();
            _catalogBackup.When(backup => backup.LoadEditableCatalog()).Throw(new FormatException(FailureMessage));
            _catalogBackup.LoadValidatedBackup().Returns(backupPreparation);

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result, Is.SameAs(backupPreparation));
        }

        [Test]
        public void PrepareChatModeration_EditableThrowsArgumentException_FallsBackToValidatedBackup()
        {
            ChatModerationPreparation backupPreparation = CreateAvailablePreparation();
            _catalogBackup.When(backup => backup.LoadEditableCatalog()).Throw(new ArgumentException(FailureMessage));
            _catalogBackup.LoadValidatedBackup().Returns(backupPreparation);

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result, Is.SameAs(backupPreparation));
        }

        [Test]
        public void PrepareChatModeration_EditableThrowsTimeoutException_FallsBackToValidatedBackup()
        {
            ChatModerationPreparation backupPreparation = CreateAvailablePreparation();
            _catalogBackup.When(backup => backup.LoadEditableCatalog()).Throw(new TimeoutException(FailureMessage));
            _catalogBackup.LoadValidatedBackup().Returns(backupPreparation);

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result, Is.SameAs(backupPreparation));
        }

        [Test]
        public void PrepareChatModeration_EditableReturnsUnavailablePreparation_FallsBackToValidatedBackup()
        {
            ChatModerationPreparation backupPreparation = CreateAvailablePreparation();
            _catalogBackup.LoadEditableCatalog().Returns(new ChatModerationPreparation());
            _catalogBackup.LoadValidatedBackup().Returns(backupPreparation);

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result, Is.SameAs(backupPreparation));
        }

        [Test]
        public void PrepareChatModeration_EditableAndBackupBothFail_DisablesChatSending()
        {
            _catalogBackup.When(backup => backup.LoadEditableCatalog())
                .Throw(new ChatModerationCatalogException(FailureTypeCatalogRead, FailureMessage, null));
            _catalogBackup.When(backup => backup.LoadValidatedBackup())
                .Throw(new ChatModerationCatalogException(FailureTypeCatalogRead, FailureMessage, null));

            ChatModerationPreparation result = _startup.PrepareChatModeration();

            Assert.That(result.IsChatSendingAvailable, Is.False);
        }

        [Test]
        public void PrepareChatModeration_EditableAndBackupBothFail_LogsErrorMessage()
        {
            bool hasLoggedError = false;
            _catalogBackup.When(backup => backup.LoadEditableCatalog())
                .Throw(new ChatModerationCatalogException(FailureTypeCatalogRead, FailureMessage, null));
            _catalogBackup.When(backup => backup.LoadValidatedBackup())
                .Throw(new ChatModerationCatalogException(FailureTypeCatalogRead, FailureMessage, null));
            _logger.When(logger => logger.Error(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedError = true);

            _startup.PrepareChatModeration();

            Assert.That(hasLoggedError, Is.True);
        }

        private static ChatModerationPreparation CreateAvailablePreparation()
        {
            ProhibitedChatExpression[] expressions = Array.Empty<ProhibitedChatExpression>();
            return new ChatModerationPreparation
            {
                Expressions = expressions,
                MessageModerator = new ChatMessageModerator(expressions)
            };
        }
    }
}
