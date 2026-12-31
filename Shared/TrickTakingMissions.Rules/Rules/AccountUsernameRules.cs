using System;
using System.Text.RegularExpressions;

namespace TrickTakingMissions.Rules.Rules
{
    /// <summary>Shares the existing account username policy between client and server.</summary>
    public static class AccountUsernameRules
    {
        public const int MinimumUsernameLength = 3;
        public const int MaximumUsernameLength = 50;
        private const string UsernamePattern = @"^[a-zA-Z0-9_\-]+$";
        private const int RegexTimeoutMilliseconds = 200;
        private static readonly TimeSpan RegexMatchTimeout = TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds);

        public static bool IsUsernameValid(string username)
        {
            bool isValid = false;

            if (!string.IsNullOrWhiteSpace(username))
            {
                string trimmedUsername = username.Trim();
                if (trimmedUsername.Length >= MinimumUsernameLength &&
                    trimmedUsername.Length <= MaximumUsernameLength &&
                    Regex.IsMatch(trimmedUsername, UsernamePattern, RegexOptions.None, RegexMatchTimeout))
                {
                    isValid = true;
                }
            }

            return isValid;
        }
    }
}
