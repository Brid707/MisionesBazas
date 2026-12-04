using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

using Application.Models;
using Domain;
using Infrastructure.Moderation;
using NUnit.Framework;

namespace Server.Infrastructure.Moderation.Tests
{
    [TestFixture]
    public sealed class TestsChatModerationCatalogBackup
    {
        private const string TempDirectoryPrefix = "ModerationBackupTests-";
        private const string EditableFolderName = "Editable";
        private const string BackupFolderName = "Backups";
        private const string BackupFileName = "ValidatedCatalog.xml";
        private const string PendingExtensionPattern = "*.tmp";
        private const string SpanishFileName = "ProhibitedChatExpressions.es-MX.xml";
        private const string EnglishFileName = "ProhibitedChatExpressions.en-US.xml";
        private const string GuidFormat = "N";
        private const int ZeroCount = 0;
        private const int ExpectedExpressionCount = 4;

        private const string UpdatedSpanishProfanityToken = "actualizadoomega";
        private const string SampleMessageWithSpanishToken = "hola bloqueoalpha mundo";

        private const string ValidSpanishCatalogXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string UpdatedSpanishCatalogXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">actualizadoomega</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string ValidEnglishCatalogXml =
            "<catalog culture=\"en-US\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"false\">blockedgamma</expression>" +
            "<expression category=\"Threat\" matchObfuscation=\"true\">threatdelta</expression>" +
            "</catalog>";
        private const string MalformedXml =
            "<catalog culture=\"es-MX\"><expression category=\"Profanity\">bloqueoalpha</catalog>";
        private const string InvalidBackupRootXml = "<otherBackup version=\"1\"></otherBackup>";
        private const string UnsupportedBackupVersionXml = "<catalogBackup version=\"2\"></catalogBackup>";
        private const string UnexpectedBackupContentXml =
            "<catalogBackup version=\"1\">unexpectedText" +
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>" +
            "<catalog culture=\"en-US\">" +
            "<expression category=\"Profanity\">blockedgamma</expression>" +
            "<expression category=\"Threat\">threatdelta</expression>" +
            "</catalog></catalogBackup>";
        private const string SingleCultureBackupXml =
            "<catalogBackup version=\"1\">" +
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog></catalogBackup>";
        private const string UnsupportedCultureBackupXml =
            "<catalogBackup version=\"1\">" +
            "<catalog culture=\"fr-FR\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog></catalogBackup>";
        private const string RepeatedCultureBackupXml =
            "<catalogBackup version=\"1\">" +
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>" +
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">blockedgamma</expression>" +
            "<expression category=\"Threat\">threatdelta</expression>" +
            "</catalog></catalogBackup>";
        private const string MissingThreatCategoryBackupXml =
            "<catalogBackup version=\"1\">" +
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "</catalog>" +
            "<catalog culture=\"en-US\">" +
            "<expression category=\"Profanity\">blockedgamma</expression>" +
            "<expression category=\"Threat\">threatdelta</expression>" +
            "</catalog></catalogBackup>";

        private string _tempDirectory;
        private string _editableDirectory;
        private string _backupDirectory;
        private string _backupPath;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(),
                TempDirectoryPrefix + Guid.NewGuid().ToString(GuidFormat));
            _editableDirectory = Path.Combine(_tempDirectory, EditableFolderName);
            _backupDirectory = Path.Combine(_tempDirectory, BackupFolderName);
            _backupPath = Path.Combine(_backupDirectory, BackupFileName);
            Directory.CreateDirectory(_editableDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, true);
            }
        }

        [Test]
        public void LoadEditableCatalog_ValidFiles_ReturnsAvailablePreparationWithWorkingModerator()
        {
            WriteEditableCatalogs(ValidSpanishCatalogXml, ValidEnglishCatalogXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            ChatModerationPreparation preparation = backup.LoadEditableCatalog();

            Assert.That(preparation.IsChatSendingAvailable &&
                preparation.Expressions.Count == ExpectedExpressionCount &&
                preparation.MessageModerator.EvaluateChatMessage(SampleMessageWithSpanishToken)
                    .DetectedInfractionCategory == ChatInfractionCategory.Profanity, Is.True);
        }

        [Test]
        public void LoadEditableCatalog_MissingFiles_ThrowsChatModerationCatalogExceptionWithIOException()
        {
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadCatalog = () => backup.LoadEditableCatalog();

            Assert.That(loadCatalog,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.InstanceOf<IOException>());
        }

        [Test]
        public void LoadEditableCatalog_MalformedXml_ThrowsChatModerationCatalogExceptionWithXmlException()
        {
            WriteEditableCatalogs(MalformedXml, ValidEnglishCatalogXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadCatalog = () => backup.LoadEditableCatalog();

            Assert.That(loadCatalog,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<XmlException>());
        }

        [Test]
        public void SaveValidatedBackup_UnavailablePreparation_ThrowsArgumentException()
        {
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);
            ChatModerationPreparation unavailablePreparation = new ChatModerationPreparation();

            TestDelegate saveBackup = () => backup.SaveValidatedBackup(unavailablePreparation);

            Assert.That(saveBackup, Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void SaveValidatedBackup_InitialSave_CreatesBackupFileAndLeavesNoTempFiles()
        {
            WriteEditableCatalogs(ValidSpanishCatalogXml, ValidEnglishCatalogXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);
            ChatModerationPreparation preparation = backup.LoadEditableCatalog();

            backup.SaveValidatedBackup(preparation);

            Assert.That(File.Exists(_backupPath) &&
                Directory.GetFiles(_backupDirectory, PendingExtensionPattern).Length == ZeroCount, Is.True);
        }

        [Test]
        public void SaveValidatedBackup_ExistingBackupFile_ReplacesContentAtomically()
        {
            WriteEditableCatalogs(ValidSpanishCatalogXml, ValidEnglishCatalogXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);
            backup.SaveValidatedBackup(backup.LoadEditableCatalog());
            WriteEditableCatalogs(UpdatedSpanishCatalogXml, ValidEnglishCatalogXml);
            ChatModerationPreparation updatedPreparation = backup.LoadEditableCatalog();

            backup.SaveValidatedBackup(updatedPreparation);

            Assert.That(backup.LoadValidatedBackup().Expressions.Any(expression =>
                expression.ExpressionText == UpdatedSpanishProfanityToken), Is.True);
        }

        [Test]
        public void SaveValidatedBackup_TargetPathIsDirectory_ThrowsChatModerationCatalogException()
        {
            WriteEditableCatalogs(ValidSpanishCatalogXml, ValidEnglishCatalogXml);
            Directory.CreateDirectory(_backupPath);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);
            ChatModerationPreparation preparation = backup.LoadEditableCatalog();

            TestDelegate saveBackup = () => backup.SaveValidatedBackup(preparation);

            Assert.That(saveBackup, Throws.TypeOf<ChatModerationCatalogException>());
        }

        [Test]
        public void LoadValidatedBackup_PreviouslySavedBackup_RoundTripsAllExpressions()
        {
            WriteEditableCatalogs(ValidSpanishCatalogXml, ValidEnglishCatalogXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);
            backup.SaveValidatedBackup(backup.LoadEditableCatalog());

            ChatModerationPreparation reloadedPreparation = backup.LoadValidatedBackup();

            Assert.That(reloadedPreparation.IsChatSendingAvailable &&
                reloadedPreparation.Expressions.Count == ExpectedExpressionCount, Is.True);
        }

        [Test]
        public void LoadValidatedBackup_MissingBackupFile_ThrowsChatModerationCatalogException()
        {
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.InstanceOf<IOException>());
        }

        [Test]
        public void LoadValidatedBackup_InvalidRootElement_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(InvalidBackupRootXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        [Test]
        public void LoadValidatedBackup_UnsupportedVersion_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(UnsupportedBackupVersionXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        [Test]
        public void LoadValidatedBackup_UnexpectedLooseContent_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(UnexpectedBackupContentXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        [Test]
        public void LoadValidatedBackup_MissingSecondCulture_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(SingleCultureBackupXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        [Test]
        public void LoadValidatedBackup_UnsupportedCulture_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(UnsupportedCultureBackupXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        [Test]
        public void LoadValidatedBackup_RepeatedCulture_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(RepeatedCultureBackupXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        [Test]
        public void LoadValidatedBackup_MissingRequiredCategory_ThrowsChatModerationCatalogException()
        {
            WriteBackupFile(MissingThreatCategoryBackupXml);
            ChatModerationCatalogBackup backup = new ChatModerationCatalogBackup(_editableDirectory, _backupPath);

            TestDelegate loadBackup = () => backup.LoadValidatedBackup();

            Assert.That(loadBackup,
                Throws.TypeOf<ChatModerationCatalogException>().With.InnerException.TypeOf<InvalidDataException>());
        }

        private void WriteEditableCatalogs(string spanishXml, string englishXml)
        {
            UTF8Encoding utf8NoBom = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(_editableDirectory, SpanishFileName), spanishXml, utf8NoBom);
            File.WriteAllText(Path.Combine(_editableDirectory, EnglishFileName), englishXml, utf8NoBom);
        }

        private void WriteBackupFile(string backupXml)
        {
            Directory.CreateDirectory(_backupDirectory);
            File.WriteAllText(_backupPath, backupXml, new UTF8Encoding(false));
        }
    }
}
