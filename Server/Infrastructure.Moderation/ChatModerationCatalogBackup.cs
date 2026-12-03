using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

using Application.Models;
using Application.Ports;
using Domain;

namespace Infrastructure.Moderation
{
    /// <summary>Prepares bilingual filters and atomically stores their validated source expressions.</summary>
    public sealed class ChatModerationCatalogBackup : IChatModerationCatalogBackup
    {
        private const string BackupRootElementName = "catalogBackup";
        private const string VersionAttributeName = "version";
        private const string SupportedBackupVersion = "1";
        private const string BackupExtensionSeparator = ".";
        private const string GuidFormatSpecifier = "N";
        private const string PendingBackupExtension = ".tmp";
        private const string BackupNewLineChars = "\r\n";
        private const int CatalogCultureElementDepth = 1;
        private const string UnavailableFilterMessage =
            "An unavailable filter cannot replace a validated catalog backup.";
        private const string InvalidBackupFormatMessage = "The validated catalog backup format is invalid.";
        private const string UnexpectedBackupContentMessage = "Unexpected catalog backup content.";
        private const string MissingSupportedCulturesMessage =
            "The validated backup must contain both supported cultures.";
        private const string InvalidOrRepeatedCultureMessage =
            "The validated backup contains an invalid or repeated culture.";

        private readonly string _editableCatalogDirectory;
        private readonly string _validatedBackupPath;

        public ChatModerationCatalogBackup(string editableCatalogDirectory, string validatedBackupPath)
        {
            _editableCatalogDirectory = editableCatalogDirectory;
            _validatedBackupPath = validatedBackupPath;
        }

        public ChatModerationPreparation LoadEditableCatalog()
        {
            return ExecuteCatalogOperation(LoadEditableCatalogCore);
        }

        public ChatModerationPreparation LoadValidatedBackup()
        {
            return ExecuteCatalogOperation(LoadValidatedBackupCore);
        }

        public void SaveValidatedBackup(ChatModerationPreparation moderationPreparation)
        {
            if (!moderationPreparation.IsChatSendingAvailable)
            {
                throw new ArgumentException(UnavailableFilterMessage);
            }

            try
            {
                SaveValidatedBackupCore(moderationPreparation);
            }
            catch (IOException ex)
            {
                throw new ChatModerationCatalogException(ex.GetType().Name, ex.Message, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ChatModerationCatalogException(ex.GetType().Name, ex.Message, ex);
            }
        }

        private ChatModerationPreparation LoadEditableCatalogCore()
        {
            IProhibitedChatExpressionCatalog catalog = new ProhibitedChatExpressionCatalog(_editableCatalogDirectory);
            return PrepareExpressions(catalog.GetAllSupportedLanguageExpressions());
        }

        private ChatModerationPreparation LoadValidatedBackupCore()
        {
            ChatCatalogReadState catalogState = new ChatCatalogReadState();
            using (XmlReader catalogReader = ChatCatalogXmlReader.OpenReader(_validatedBackupPath, true))
            {
                ReadBackup(catalogReader, catalogState);
            }

            IReadOnlyCollection<ProhibitedChatExpression> prohibitedChatExpressions = catalogState.Expressions;
            ChatCatalogXmlReader.ValidateCategories(prohibitedChatExpressions);
            return PrepareExpressions(prohibitedChatExpressions);
        }

        private void SaveValidatedBackupCore(ChatModerationPreparation moderationPreparation)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_validatedBackupPath));
            string pendingBackupPath = _validatedBackupPath + BackupExtensionSeparator +
                Guid.NewGuid().ToString(GuidFormatSpecifier) + PendingBackupExtension;
            WriteBackup(pendingBackupPath, moderationPreparation.Expressions);
            // Replacement preserves the previous complete version if publication fails.
            if (File.Exists(_validatedBackupPath))
            {
                File.Replace(pendingBackupPath, _validatedBackupPath, null);
            }
            else
            {
                File.Move(pendingBackupPath, _validatedBackupPath);
            }
        }

        private static ChatModerationPreparation ExecuteCatalogOperation(
            Func<ChatModerationPreparation> catalogOperation)
        {
            ChatModerationPreparation preparation;
            try
            {
                preparation = catalogOperation();
            }
            catch (InvalidDataException ex)
            {
                throw new ChatModerationCatalogException(ex.GetType().Name, ex.Message, ex);
            }
            catch (IOException ex)
            {
                throw new ChatModerationCatalogException(ex.GetType().Name, ex.Message, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ChatModerationCatalogException(ex.GetType().Name, ex.Message, ex);
            }
            catch (XmlException ex)
            {
                throw new ChatModerationCatalogException(ex.GetType().Name, ex.Message, ex);
            }

            return preparation;
        }

        private static ChatModerationPreparation PrepareExpressions(
            IReadOnlyCollection<ProhibitedChatExpression> prohibitedChatExpressions)
        {
            return new ChatModerationPreparation
            {
                Expressions = prohibitedChatExpressions,
                MessageModerator = new ChatMessageModerator(prohibitedChatExpressions)
            };
        }

        private static void ReadBackup(XmlReader catalogReader, ChatCatalogReadState catalogState)
        {
            catalogReader.MoveToContent();
            if (catalogReader.Name != BackupRootElementName ||
                catalogReader.GetAttribute(VersionAttributeName) != SupportedBackupVersion)
            {
                throw new InvalidDataException(InvalidBackupFormatMessage);
            }

            HashSet<string> loadedCultures = new HashSet<string>();
            while (catalogReader.Read())
            {
                if (catalogReader.NodeType == XmlNodeType.Element)
                {
                    ReadBackupCulture(catalogReader, catalogState, loadedCultures);
                }
                else if (catalogReader.NodeType != XmlNodeType.EndElement &&
                    catalogReader.NodeType != XmlNodeType.Whitespace)
                {
                    throw new InvalidDataException(UnexpectedBackupContentMessage);
                }
            }

            if (loadedCultures.Count != ChatCatalogXmlReader.SupportedCultures.Length)
            {
                throw new InvalidDataException(MissingSupportedCulturesMessage);
            }
        }

        private static void ReadBackupCulture(XmlReader catalogReader, ChatCatalogReadState catalogState,
            HashSet<string> loadedCultures)
        {
            string cultureName = catalogReader.GetAttribute(ChatCatalogXmlReader.CultureAttributeName);
            bool isSupportedCulture = cultureName == ChatCatalogXmlReader.SpanishMexicoCulture ||
                cultureName == ChatCatalogXmlReader.EnglishUnitedStatesCulture;
            if (catalogReader.Depth != CatalogCultureElementDepth || !isSupportedCulture ||
                !loadedCultures.Add(cultureName))
            {
                throw new InvalidDataException(InvalidOrRepeatedCultureMessage);
            }

            using (XmlReader cultureReader = catalogReader.ReadSubtree())
            {
                ChatCatalogXmlReader.ReadCatalog(cultureReader, cultureName, catalogState);
            }
        }

        private static void WriteBackup(string backupPath,
            IReadOnlyCollection<ProhibitedChatExpression> prohibitedChatExpressions)
        {
            XmlWriterSettings backupWriterSettings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true,
                NewLineChars = BackupNewLineChars
            };
            using (XmlWriter catalogWriter = XmlWriter.Create(backupPath, backupWriterSettings))
            {
                catalogWriter.WriteStartElement(BackupRootElementName);
                catalogWriter.WriteAttributeString(VersionAttributeName, SupportedBackupVersion);
                foreach (string cultureName in ChatCatalogXmlReader.SupportedCultures)
                {
                    WriteCulture(catalogWriter, cultureName, prohibitedChatExpressions);
                }

                catalogWriter.WriteEndElement();
            }
        }

        private static void WriteCulture(XmlWriter catalogWriter, string cultureName,
            IReadOnlyCollection<ProhibitedChatExpression> prohibitedChatExpressions)
        {
            catalogWriter.WriteStartElement(ChatCatalogXmlReader.CatalogElementName);
            catalogWriter.WriteAttributeString(ChatCatalogXmlReader.CultureAttributeName, cultureName);
            foreach (ProhibitedChatExpression expression in
                prohibitedChatExpressions.Where(expression => expression.ExpressionCultureName == cultureName))
            {
                catalogWriter.WriteStartElement(ChatCatalogXmlReader.ExpressionElementName);
                catalogWriter.WriteAttributeString(ChatCatalogXmlReader.CategoryAttributeName,
                    expression.InfractionCategory.ToString());
                catalogWriter.WriteAttributeString(ChatCatalogXmlReader.MatchObfuscationAttributeName,
                    XmlConvert.ToString(expression.CanMatchObfuscatedLetters));
                catalogWriter.WriteString(expression.ExpressionText);
                catalogWriter.WriteEndElement();
            }

            catalogWriter.WriteEndElement();
        }
    }
}
