using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Domain;
using Infrastructure.Moderation;
using NUnit.Framework;

namespace Server.Infrastructure.Moderation.Tests
{
    [TestFixture]
    public sealed class TestsProhibitedChatExpressionCatalog
    {
        private const string SpanishCulture = "es-MX";
        private const string EnglishCulture = "en-US";
        private const string UnsupportedCulture = "fr-FR";
        private const string SpanishFileName = "ProhibitedChatExpressions.es-MX.xml";
        private const string EnglishFileName = "ProhibitedChatExpressions.en-US.xml";
        private const string TempDirectoryPrefix = "ModerationCatalogTests-";
        private const string GuidFormat = "N";

        private const string SpanishProfanityToken = "bloqueoalpha";
        private const string SpanishThreatToken = "amenazabeta";
        private const string EnglishProfanityToken = "blockedgamma";
        private const string EnglishThreatToken = "threatdelta";
        private const string TrimmedToken = "espaciadozeta";
        private const string CdataToken = "cdatatoken";
        private const string DuplicateUpperToken = "BLOQUEOALPHA";
        private const string EntryPrefix = "tokenentry";

        private const int ExpectedDefaultExpressionCount = 4;
        private const int OverLimitExpressionLength = 161;
        private const int ExceedingEntryCount = 2001;
        private const int ExceedingFileSizeBytes = 1048577;
        private const int ZeroIndex = 0;
        private const char PaddingCharacter = 'a';

        private const string ValidSpanishCatalogXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string ValidEnglishCatalogXml =
            "<catalog culture=\"en-US\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"false\">blockedgamma</expression>" +
            "<expression category=\"Threat\" matchObfuscation=\"true\">threatdelta</expression>" +
            "</catalog>";
        private const string TrimmedAndCdataSpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">   espaciadozeta   </expression>" +
            "<expression category=\"Threat\"><![CDATA[cdatatoken]]></expression>" +
            "</catalog>";
        private const string IdenticalDuplicateSpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">bloqueoalpha</expression>" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">BLOQUEOALPHA</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string ConflictingCategorySpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\" matchObfuscation=\"true\">BLOQUEOALPHA</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string ConflictingObfuscationSpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\" matchObfuscation=\"true\">bloqueoalpha</expression>" +
            "<expression category=\"Profanity\" matchObfuscation=\"false\">BLOQUEOALPHA</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string EmptyExpressionSpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">   </expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string WrongRootSpanishXml =
            "<dictionary culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</dictionary>";
        private const string WrongCultureSpanishXml =
            "<catalog culture=\"fr-FR\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string UnknownChildElementSpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<word category=\"Profanity\">bloqueoalpha</word>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string NestedExpressionElementSpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\"><inner>bloqueoalpha</inner></expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string LooseTextContentSpanishXml =
            "<catalog culture=\"es-MX\">looseText" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string InvalidCategorySpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"UnknownCategory\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string MissingThreatCategorySpanishXml =
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "</catalog>";
        private const string DtdCatalogSpanishXml =
            "<!DOCTYPE catalog [<!ENTITY sample \"bloqueoalpha\">]>" +
            "<catalog culture=\"es-MX\">" +
            "<expression category=\"Profanity\">bloqueoalpha</expression>" +
            "<expression category=\"Threat\">amenazabeta</expression>" +
            "</catalog>";
        private const string MalformedCatalogSpanishXml =
            "<catalog culture=\"es-MX\"><expression category=\"Profanity\">bloqueoalpha</catalog>";
        private const string CatalogHeaderSpanish = "<catalog culture=\"es-MX\">";
        private const string CatalogFooter = "</catalog>";
        private const string ProfanityExpressionPrefix = "<expression category=\"Profanity\">";
        private const string ThreatExpressionElement = "<expression category=\"Threat\">amenazabeta</expression>";
        private const string ExpressionSuffix = "</expression>";

        private string _tempDirectory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(),
                TempDirectoryPrefix + Guid.NewGuid().ToString(GuidFormat));
            Directory.CreateDirectory(_tempDirectory);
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
        public void Constructor_ValidBilingualCatalogs_LoadsAllSupportedExpressions()
        {
            WriteCatalogFiles(ValidSpanishCatalogXml, ValidEnglishCatalogXml);

            ProhibitedChatExpressionCatalog catalog = new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(catalog.GetAllSupportedLanguageExpressions().Count, Is.EqualTo(ExpectedDefaultExpressionCount));
        }

        [Test]
        public void Constructor_ValidBilingualCatalogs_DefaultsMatchObfuscationToFalseWhenOmitted()
        {
            WriteCatalogFiles(ValidSpanishCatalogXml, ValidEnglishCatalogXml);

            ProhibitedChatExpressionCatalog catalog = new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(catalog.GetAllSupportedLanguageExpressions().Single(expression =>
                expression.ExpressionText == SpanishThreatToken &&
                expression.ExpressionCultureName == SpanishCulture).CanMatchObfuscatedLetters, Is.False);
        }

        [Test]
        public void Constructor_TrimmedAndCdataExpressions_ReadsNormalizedValues()
        {
            WriteCatalogFiles(TrimmedAndCdataSpanishXml, ValidEnglishCatalogXml);

            ProhibitedChatExpressionCatalog catalog = new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(catalog.GetAllSupportedLanguageExpressions().Any(expression =>
                expression.ExpressionText == TrimmedToken) &&
                catalog.GetAllSupportedLanguageExpressions().Any(expression => expression.ExpressionText == CdataToken),
                Is.True);
        }

        [Test]
        public void Constructor_IdenticalNormalizedDuplicate_DeduplicatesWithoutThrowing()
        {
            WriteCatalogFiles(IdenticalDuplicateSpanishXml, ValidEnglishCatalogXml);

            ProhibitedChatExpressionCatalog catalog = new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(catalog.GetAllSupportedLanguageExpressions().Count == ExpectedDefaultExpressionCount &&
                !catalog.GetAllSupportedLanguageExpressions().Any(expression =>
                    expression.ExpressionText == DuplicateUpperToken), Is.True);
        }

        [Test]
        public void Constructor_ConflictingDuplicateCategory_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(ConflictingCategorySpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_ConflictingDuplicateObfuscation_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(ConflictingObfuscationSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_EmptyExpressionText_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(EmptyExpressionSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_ExpressionExceedingMaximumLength_ThrowsInvalidDataException()
        {
            string overlongExpression = new string(PaddingCharacter, OverLimitExpressionLength);
            string spanishXml = CatalogHeaderSpanish + ProfanityExpressionPrefix + overlongExpression +
                ExpressionSuffix + ThreatExpressionElement + CatalogFooter;
            WriteCatalogFiles(spanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_InvalidCatalogRootElement_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(WrongRootSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_MismatchedCultureAttribute_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(WrongCultureSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_UnknownChildElement_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(UnknownChildElementSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_NestedElementInsideExpression_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(NestedExpressionElementSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_UnexpectedTextInsideCatalog_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(LooseTextContentSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_InvalidExpressionCategory_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(InvalidCategorySpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_MissingRequiredThreatCategory_ThrowsInvalidDataException()
        {
            WriteCatalogFiles(MissingThreatCategorySpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_EntryCountExceedingMaximumBudget_ThrowsInvalidDataException()
        {
            StringBuilder catalogBuilder = new StringBuilder(CatalogHeaderSpanish);
            for (int entryIndex = ZeroIndex; entryIndex < ExceedingEntryCount; entryIndex++)
            {
                catalogBuilder.Append(ProfanityExpressionPrefix);
                catalogBuilder.Append(EntryPrefix);
                catalogBuilder.Append(entryIndex);
                catalogBuilder.Append(ExpressionSuffix);
            }
            catalogBuilder.Append(ThreatExpressionElement);
            catalogBuilder.Append(CatalogFooter);
            WriteCatalogFiles(catalogBuilder.ToString(), ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_FileExceedingByteSizeBudget_ThrowsInvalidDataException()
        {
            string spanishPath = Path.Combine(_tempDirectory, SpanishFileName);
            File.WriteAllText(spanishPath, new string(PaddingCharacter, ExceedingFileSizeBytes),
                new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(_tempDirectory, EnglishFileName), ValidEnglishCatalogXml,
                new UTF8Encoding(false));

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void Constructor_CatalogWithDtdDeclaration_ThrowsXmlException()
        {
            WriteCatalogFiles(DtdCatalogSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<XmlException>());
        }

        [Test]
        public void Constructor_MalformedXmlCatalog_ThrowsXmlException()
        {
            WriteCatalogFiles(MalformedCatalogSpanishXml, ValidEnglishCatalogXml);

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<XmlException>());
        }

        [Test]
        public void Constructor_MissingEnglishCatalogFile_ThrowsFileNotFoundException()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SpanishFileName), ValidSpanishCatalogXml,
                new UTF8Encoding(false));

            TestDelegate loadCatalog = () => new ProhibitedChatExpressionCatalog(_tempDirectory);

            Assert.That(loadCatalog, Throws.TypeOf<FileNotFoundException>());
        }

        [Test]
        public void GetAllSupportedLanguageExpressions_ValidCatalogs_PreservesCulturesAndCategories()
        {
            WriteCatalogFiles(ValidSpanishCatalogXml, ValidEnglishCatalogXml);
            ProhibitedChatExpressionCatalog catalog = new ProhibitedChatExpressionCatalog(_tempDirectory);

            IReadOnlyCollection<ProhibitedChatExpression> expressions = catalog.GetAllSupportedLanguageExpressions();

            Assert.That(expressions.Any(expression => expression.ExpressionText == SpanishProfanityToken &&
                expression.ExpressionCultureName == SpanishCulture &&
                expression.InfractionCategory == ChatInfractionCategory.Profanity) &&
                expressions.Any(expression => expression.ExpressionText == EnglishProfanityToken &&
                    expression.ExpressionCultureName == EnglishCulture) &&
                expressions.Any(expression => expression.ExpressionText == EnglishThreatToken &&
                    expression.InfractionCategory == ChatInfractionCategory.Threat) &&
                !expressions.Any(expression => expression.ExpressionCultureName == UnsupportedCulture), Is.True);
        }

        private void WriteCatalogFiles(string spanishXml, string englishXml)
        {
            UTF8Encoding utf8NoBom = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(_tempDirectory, SpanishFileName), spanishXml, utf8NoBom);
            File.WriteAllText(Path.Combine(_tempDirectory, EnglishFileName), englishXml, utf8NoBom);
        }
    }
}
