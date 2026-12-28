using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Domain;

namespace Infrastructure.Moderation
{
    /// <summary>Reads the catalog structure forward-only without retaining an XML document tree.</summary>
    internal static class ChatCatalogXmlReader
    {
        internal const string SpanishMexicoCulture = "es-MX";
        internal const string EnglishUnitedStatesCulture = "en-US";
        internal const string CatalogElementName = "catalog";
        internal const string CultureAttributeName = "culture";
        internal const string ExpressionElementName = "expression";
        internal const string CategoryAttributeName = "category";
        internal const string MatchObfuscationAttributeName = "matchObfuscation";

        private const long MaximumCatalogCharacters = 262144;
        private const long MaximumCatalogFileBytes = 1048576;
        private const int CombinedBackupBudgetMultiplier = 2;
        private const string DefaultMatchObfuscationValue = "false";
        private const string ProfanityCategoryName = "Profanity";
        private const string ThreatCategoryName = "Threat";
        private const string FileSizeBudgetExceededMessage = "The chat catalog exceeds its file size budget.";
        private const string InvalidCatalogRootMessage = "The catalog root or culture is invalid.";
        private const string MissingRequiredCategoriesMessage =
            "Each chat catalog must include Profanity and Threat categories.";
        private const string InvalidCatalogElementMessage = "Only expression elements are allowed inside a catalog.";
        private const string UnexpectedCatalogContentMessage = "Unexpected content inside the chat catalog.";
        private const string EmptyOrLongExpressionMessage =
            "The chat expression is empty or exceeds its length limit.";
        private const string NestedExpressionElementMessage =
            "Nested elements are not allowed inside an expression.";
        private const string ExpressionLengthExceededMessage = "The chat expression exceeds its length limit.";
        private const string InvalidExpressionCategoryMessage =
            "The expression category must be Profanity or Threat.";
        private const string CatalogErrorFormat = "{0} Source: {1}; line {2}.";

        internal static readonly string[] SupportedCultures = { SpanishMexicoCulture, EnglishUnitedStatesCulture };

        internal static XmlReader OpenReader(string catalogPath, bool isCombinedBackup)
        {
            long maximumCharacters = MaximumCatalogCharacters;
            if (isCombinedBackup)
            {
                maximumCharacters *= CombinedBackupBudgetMultiplier;
            }

            long maximumFileBytes = isCombinedBackup
                ? MaximumCatalogFileBytes * CombinedBackupBudgetMultiplier
                : MaximumCatalogFileBytes;
            FileStream catalogStream = new FileStream(catalogPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            XmlReader catalogReader = null;
            try
            {
                if (catalogStream.Length > maximumFileBytes)
                {
                    throw new InvalidDataException(FileSizeBudgetExceededMessage);
                }

                catalogReader = XmlReader.Create(catalogStream, new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = maximumCharacters,
                    IgnoreComments = true,
                    IgnoreWhitespace = true,
                    CloseInput = true
                }, catalogPath);
            }
            finally
            {
                if (catalogReader == null)
                {
                    catalogStream.Dispose();
                }
            }

            return catalogReader;
        }

        internal static void ReadCatalog(XmlReader catalogReader, string expectedCulture,
            ChatCatalogReadState catalogState)
        {
            catalogReader.MoveToContent();
            if (catalogReader.Name != CatalogElementName ||
                catalogReader.GetAttribute(CultureAttributeName) != expectedCulture)
            {
                throw CreateCatalogError(catalogReader, InvalidCatalogRootMessage);
            }

            int catalogDepth = catalogReader.Depth;
            while (catalogReader.Read() && catalogReader.Depth > catalogDepth)
            {
                ReadCatalogNode(catalogReader, expectedCulture, catalogState);
            }
        }

        internal static void ValidateCategories(IReadOnlyCollection<ProhibitedChatExpression> expressions)
        {
            foreach (string cultureName in SupportedCultures)
            {
                bool hasProfanity = expressions.Any(expression => expression.ExpressionCultureName == cultureName &&
                    expression.InfractionCategory == ChatInfractionCategory.Profanity);
                bool hasThreats = expressions.Any(expression => expression.ExpressionCultureName == cultureName &&
                    expression.InfractionCategory == ChatInfractionCategory.Threat);
                if (!hasProfanity || !hasThreats)
                {
                    throw new InvalidDataException(MissingRequiredCategoriesMessage);
                }
            }
        }

        private static void ReadCatalogNode(XmlReader catalogReader, string cultureName,
            ChatCatalogReadState catalogState)
        {
            if (catalogReader.NodeType == XmlNodeType.Element)
            {
                if (catalogReader.Name != ExpressionElementName)
                {
                    throw CreateCatalogError(catalogReader, InvalidCatalogElementMessage);
                }

                catalogState.AddExpression(ReadExpression(catalogReader, cultureName));
            }
            else if (catalogReader.NodeType != XmlNodeType.EndElement &&
                catalogReader.NodeType != XmlNodeType.Whitespace)
            {
                throw CreateCatalogError(catalogReader, UnexpectedCatalogContentMessage);
            }
        }

        private static ProhibitedChatExpression ReadExpression(XmlReader catalogReader, string cultureName)
        {
            ChatInfractionCategory infractionCategory = ReadCategory(catalogReader);
            bool canMatchObfuscation = XmlConvert.ToBoolean(
                catalogReader.GetAttribute(MatchObfuscationAttributeName) ?? DefaultMatchObfuscationValue);
            string expressionText;
            using (XmlReader expressionReader = catalogReader.ReadSubtree())
            {
                expressionReader.Read();
                expressionText = ReadExpressionText(expressionReader).Trim();
            }

            if (expressionText.Length == 0 ||
                expressionText.Length > ChatCatalogReadState.MaximumCatalogExpressionLength)
            {
                throw CreateCatalogError(catalogReader, EmptyOrLongExpressionMessage);
            }

            return new ProhibitedChatExpression
            {
                ExpressionText = expressionText,
                ExpressionCultureName = cultureName,
                InfractionCategory = infractionCategory,
                CanMatchObfuscatedLetters = canMatchObfuscation
            };
        }

        private static string ReadExpressionText(XmlReader expressionReader)
        {
            StringBuilder expressionText = new StringBuilder();
            char[] expressionTextBuffer = new char[ChatCatalogReadState.MaximumCatalogExpressionLength];
            while (expressionReader.Read())
            {
                if (expressionReader.NodeType == XmlNodeType.Text || expressionReader.NodeType == XmlNodeType.CDATA ||
                    expressionReader.NodeType == XmlNodeType.SignificantWhitespace)
                {
                    AppendExpressionText(expressionReader, expressionText, expressionTextBuffer);
                }
                else if (expressionReader.NodeType == XmlNodeType.Element)
                {
                    throw CreateCatalogError(expressionReader, NestedExpressionElementMessage);
                }
            }

            return expressionText.ToString();
        }

        private static void AppendExpressionText(XmlReader expressionReader, StringBuilder expressionText,
            char[] expressionTextBuffer)
        {
            int readCharacterCount = expressionReader.ReadValueChunk(
                expressionTextBuffer, 0, expressionTextBuffer.Length);
            while (readCharacterCount > 0)
            {
                if (expressionText.Length + readCharacterCount > ChatCatalogReadState.MaximumCatalogExpressionLength)
                {
                    throw CreateCatalogError(expressionReader, ExpressionLengthExceededMessage);
                }

                expressionText.Append(expressionTextBuffer, 0, readCharacterCount);
                readCharacterCount = expressionReader.ReadValueChunk(
                    expressionTextBuffer, 0, expressionTextBuffer.Length);
            }
        }

        private static ChatInfractionCategory ReadCategory(XmlReader catalogReader)
        {
            ChatInfractionCategory infractionCategory;
            switch (catalogReader.GetAttribute(CategoryAttributeName))
            {
                case ProfanityCategoryName: infractionCategory = ChatInfractionCategory.Profanity; break;
                case ThreatCategoryName: infractionCategory = ChatInfractionCategory.Threat; break;
                default: throw CreateCatalogError(catalogReader, InvalidExpressionCategoryMessage);
            }

            return infractionCategory;
        }

        private static InvalidDataException CreateCatalogError(XmlReader catalogReader, string validationFailureReason)
        {
            IXmlLineInfo location = catalogReader as IXmlLineInfo;
            return new InvalidDataException(string.Format(CultureInfo.InvariantCulture, CatalogErrorFormat,
                new object[] { validationFailureReason, catalogReader.BaseURI, location?.LineNumber ?? 0 }));
        }
    }
}
