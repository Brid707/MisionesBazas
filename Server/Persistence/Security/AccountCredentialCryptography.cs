using System;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text;

using Application.Models;
using Application.Ports;
using TrickTakingMissions.Rules.Rules;

namespace Persistence.Security
{
    /// <summary>Keeps legacy SHA-256 password compatibility and stores its HMAC key protected by Windows
    /// DPAPI.</summary>
    public sealed class AccountCredentialCryptography : IAccountCredentialCryptography
    {
        private const int SecretByteCount = 32;
        private const string CryptographyFailureMessage = "Account credential cryptography is unavailable.";
        private const int DecimalDigitCount = 10;
        private const int AcceptedRandomByteLimit = (byte.MaxValue + 1) / DecimalDigitCount * DecimalDigitCount;
        private const string ChallengeSecretFileName = "account-challenge-secret.bin";
        private const string HexByteFormat = "x2";

        private readonly byte[] _challengeSecret;

        public AccountCredentialCryptography(string secretDirectory)
        {
            Directory.CreateDirectory(secretDirectory);
            string secretPath = Path.Combine(secretDirectory, ChallengeSecretFileName);
            if (!File.Exists(secretPath))
            {
                byte[] secret = new byte[SecretByteCount];
                using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
                {
                    generator.GetBytes(secret);
                }

                byte[] protectedSecret = ProtectedData.Protect(secret, null, DataProtectionScope.CurrentUser);
                using (var stream = new FileStream(secretPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(protectedSecret, 0, protectedSecret.Length);
                }

                Array.Clear(secret, 0, secret.Length);
            }

            _challengeSecret = ProtectedData.Unprotect(File.ReadAllBytes(secretPath), null,
                DataProtectionScope.CurrentUser);
        }

        public string GenerateVerificationCode()
        {
            return ExecuteCryptographicOperation(CreateVerificationCode);
        }

        public string GenerateAuthorizationToken()
        {
            return ExecuteCryptographicOperation(CreateAuthorizationToken);
        }

        public byte[] ComputeDigest(string value)
        {
            return ExecuteCryptographicOperation(() => CreateDigest(value));
        }

        public string ComputePasswordHash(string password)
        {
            return ExecuteCryptographicOperation(() => CreatePasswordHash(password));
        }

        internal static T ExecuteCryptographicOperation<T>(Func<T> operation)
        {
            T result;
            try
            {
                result = operation();
            }
            catch (CryptographicException ex)
            {
                throw new AccountCredentialCryptographyException(CryptographyFailureMessage, ex);
            }
            catch (SecurityException ex)
            {
                throw new AccountCredentialCryptographyException(CryptographyFailureMessage, ex);
            }
            return result;
        }

        private static string CreateVerificationCode()
        {
            var code = new StringBuilder();
            var randomByte = new byte[1];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                while (code.Length < AccountCredentialRules.VerificationCodeDigitCount)
                {
                    generator.GetBytes(randomByte);
                    if (randomByte[0] < AcceptedRandomByteLimit)
                    {
                        code.Append((char)('0' + randomByte[0] % DecimalDigitCount));
                    }
                }
            }

            return code.ToString();
        }

        private static string CreateAuthorizationToken()
        {
            var token = new byte[SecretByteCount];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(token);
            }

            return Convert.ToBase64String(token);
        }

        private byte[] CreateDigest(string value)
        {
            byte[] digest;
            using (var hmac = new HMACSHA256(_challengeSecret))
            {
                digest = hmac.ComputeHash(Encoding.UTF8.GetBytes(value));
            }

            return digest;
        }

        private static string CreatePasswordHash(string password)
        {
            var text = new StringBuilder();
            using (SHA256 algorithm = SHA256.Create())
            {
                foreach (byte value in algorithm.ComputeHash(Encoding.UTF8.GetBytes(password)))
                {
                    text.Append(value.ToString(HexByteFormat, System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            return text.ToString();
        }
    }
}
