using System;
using System.Linq;
using System.Net.Mail;

namespace TrickTakingMissions.Rules.Rules
{
    /// <summary>Shares bounded input rules; only the server authorizes and consumes account challenges.</summary>
    public static class AccountCredentialRules
    {
        public const byte RegistrationVerificationPurpose = 1;
        public const byte PasswordRecoveryPurpose = 2;
        public const int VerificationCodeDigitCount = 6;
        public const int MaximumPasswordLength = 128;
        public const int MinimumPasswordLength = 8;
        public const int MaximumEmailLength = 150;
        public const int MaximumVisibleEmailPrefixLength = 3;
        public const int MaximumEmailCultureNameLength = 5;
        public const int MaximumResetAuthorizationTokenLength = 64;
        public const int MaximumAccountSessionTokenLength = 256;
        public const int VerificationLifetimeMinutes = 10;
        public const int ResetAuthorizationLifetimeMinutes = 5;
        public const int MaximumVerificationAttempts = 5;
        public const int ResendCooldownSeconds = 60;
        public const int EmailRequestWindowHours = 1;
        public const int OriginRequestWindowMinutes = 10;
        public const int MaximumRequestsPerEmailHour = 5;
        public const int MaximumRequestsPerOriginTenMinutes = 20;
        private const string SpanishMexicoCultureName = "es-MX";
        private const string EnglishUnitedStatesCultureName = "en-US";
        private const string MaskedEmailPlaceholder = "***";

        public static bool IsSupportedCulture(string culture)
        {
            return culture == SpanishMexicoCultureName || culture == EnglishUnitedStatesCultureName;
        }

        public static bool IsEmailValid(string email)
        {
            bool isValid = false;
            if (!string.IsNullOrWhiteSpace(email) && email.Length <= MaximumEmailLength && !email.Contains("\r") &&
                !email.Contains("\n"))
            {
                try
                {
                    isValid = new MailAddress(email).Address == email;
                }
                catch (FormatException)
                {
                    isValid = false;
                }
            }

            return isValid;
        }

        public static bool IsPasswordValid(string password)
        {
            return password != null && password.Length >= MinimumPasswordLength &&
                password.Length <= MaximumPasswordLength && password.Any(char.IsDigit) && password.Any(character =>
                !char.IsLetterOrDigit(character));
        }

        public static bool IsVerificationCodeValid(string code)
        {
            return code != null && code.Length == VerificationCodeDigitCount && code.All(character =>
                character >= '0' && character <= '9');
        }

        public static string MaskEmail(string email)
        {
            string maskedEmail = string.Empty;
            if (IsEmailValid(email))
            {
                int atIndex = email.IndexOf('@');
                int visiblePrefixLength = Math.Min(MaximumVisibleEmailPrefixLength, Math.Max(0, atIndex - 1));
                maskedEmail = email.Substring(0, visiblePrefixLength) + MaskedEmailPlaceholder +
                    email.Substring(atIndex);
            }

            return maskedEmail;
        }
    }
}
