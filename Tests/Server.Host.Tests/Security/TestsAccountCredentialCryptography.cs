using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

using NUnit.Framework;
using Persistence.Security;
using TrickTakingMissions.Rules.Rules;

namespace Server.Host.Tests.Security
{
    [TestFixture]
    public sealed class TestsAccountCredentialCryptography
    {
        private const string TempDirectoryPrefix = "CredentialCryptoTests-";
        private const string PrimarySubdirectory = "Primary";
        private const string SecondarySubdirectory = "Secondary";
        private const string SecretFileName = "account-challenge-secret.bin";
        private const string GuidFormat = "N";
        private const string SampleInputValue = "player@example.com:123456";
        private const string AlternateInputValue = "other@example.com:654321";
        private const string StandardVectorInput = "abc";
        private const string StandardVectorUpperInput = "ABC";
        private const string StandardVectorExpectedSha256 =
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

        private const int ExpectedDigestByteLength = 32;
        private const int ExpectedTokenByteLength = 32;
        private const byte CorruptSecretByte = 1;

        private string _tempDirectory;
        private string _primarySecretDirectory;
        private string _secondarySecretDirectory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(),
                TempDirectoryPrefix + Guid.NewGuid().ToString(GuidFormat));
            _primarySecretDirectory = Path.Combine(_tempDirectory, PrimarySubdirectory);
            _secondarySecretDirectory = Path.Combine(_tempDirectory, SecondarySubdirectory);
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
        public void Constructor_NewDirectory_CreatesProtectedChallengeSecretFile()
        {
            string expectedSecretPath = Path.Combine(_primarySecretDirectory, SecretFileName);

            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);

            Assert.That(cryptography != null && File.Exists(expectedSecretPath), Is.True);
        }

        [Test]
        public void Constructor_CorruptedSecretFile_ThrowsCryptographicException()
        {
            Directory.CreateDirectory(_primarySecretDirectory);
            File.WriteAllBytes(Path.Combine(_primarySecretDirectory, SecretFileName), new[] { CorruptSecretByte });

            TestDelegate createCryptography = () => new AccountCredentialCryptography(_primarySecretDirectory);

            Assert.That(createCryptography, Throws.TypeOf<CryptographicException>());
        }

        [Test]
        public void GenerateVerificationCode_DefaultInvocation_ReturnsExpectedDigitCountNumericCode()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);

            string code = cryptography.GenerateVerificationCode();

            Assert.That(code.Length == AccountCredentialRules.VerificationCodeDigitCount &&
                code.All(char.IsDigit), Is.True);
        }

        [Test]
        public void GenerateAuthorizationToken_DefaultInvocation_ReturnsThirtyTwoByteBase64Token()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);

            string token = cryptography.GenerateAuthorizationToken();

            Assert.That(Convert.FromBase64String(token).Length, Is.EqualTo(ExpectedTokenByteLength));
        }

        [Test]
        public void GenerateAuthorizationToken_ConsecutiveCalls_ReturnsDistinctTokens()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);
            string firstToken = cryptography.GenerateAuthorizationToken();

            string secondToken = cryptography.GenerateAuthorizationToken();

            Assert.That(secondToken, Is.Not.EqualTo(firstToken));
        }

        [Test]
        public void ComputeDigest_SameInput_ReturnsDeterministicThirtyTwoByteDigest()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);
            byte[] firstDigest = cryptography.ComputeDigest(SampleInputValue);

            byte[] secondDigest = cryptography.ComputeDigest(SampleInputValue);

            Assert.That(firstDigest.Length == ExpectedDigestByteLength && firstDigest.SequenceEqual(secondDigest),
                Is.True);
        }

        [Test]
        public void ComputeDigest_DifferentInputs_ReturnsDifferentDigests()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);
            byte[] firstDigest = cryptography.ComputeDigest(SampleInputValue);

            byte[] secondDigest = cryptography.ComputeDigest(AlternateInputValue);

            Assert.That(firstDigest.SequenceEqual(secondDigest), Is.False);
        }

        [Test]
        public void ComputeDigest_ReloadedFromSameDirectory_ProducesMatchingDigest()
        {
            AccountCredentialCryptography initialCryptography =
                new AccountCredentialCryptography(_primarySecretDirectory);
            byte[] initialDigest = initialCryptography.ComputeDigest(SampleInputValue);
            AccountCredentialCryptography reloadedCryptography =
                new AccountCredentialCryptography(_primarySecretDirectory);

            byte[] reloadedDigest = reloadedCryptography.ComputeDigest(SampleInputValue);

            Assert.That(reloadedDigest.SequenceEqual(initialDigest), Is.True);
        }

        [Test]
        public void ComputeDigest_DifferentSecretDirectories_ProducesDifferentDigests()
        {
            AccountCredentialCryptography primaryCryptography =
                new AccountCredentialCryptography(_primarySecretDirectory);
            AccountCredentialCryptography secondaryCryptography =
                new AccountCredentialCryptography(_secondarySecretDirectory);
            byte[] primaryDigest = primaryCryptography.ComputeDigest(SampleInputValue);

            byte[] secondaryDigest = secondaryCryptography.ComputeDigest(SampleInputValue);

            Assert.That(secondaryDigest.SequenceEqual(primaryDigest), Is.False);
        }

        [Test]
        public void ComputePasswordHash_KnownStandardVector_ReturnsLowercaseHexSha256()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);

            string passwordHash = cryptography.ComputePasswordHash(StandardVectorInput);

            Assert.That(passwordHash, Is.EqualTo(StandardVectorExpectedSha256));
        }

        [Test]
        public void ComputePasswordHash_DifferentCasing_ProducesDifferentHashes()
        {
            AccountCredentialCryptography cryptography = new AccountCredentialCryptography(_primarySecretDirectory);
            string lowercaseHash = cryptography.ComputePasswordHash(StandardVectorInput);

            string uppercaseHash = cryptography.ComputePasswordHash(StandardVectorUpperInput);

            Assert.That(uppercaseHash, Is.Not.EqualTo(lowercaseHash));
        }
    }
}
