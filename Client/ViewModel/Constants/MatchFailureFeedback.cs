namespace ViewModel.Constants
{
    /// <summary>Resolves the localized resource keys that describe rejected match operations.</summary>
    internal static class MatchFailureFeedback
    {
        private const string MatchUnavailableReason = "MatchUnavailable";
        private const string MatchUnavailableKey = "Common_Error_MatchUnavailable";

        /// <summary>Composes the key of a rejection, sharing the text used when the match is unavailable.</summary>
        /// <param name="errorPrefix">The resource prefix of the operation that was rejected.</param>
        /// <param name="failureReason">The name of the failure reason reported by the server.</param>
        /// <returns>The resource key consumed by the match views.</returns>
        public static string CreateResourceKey(string errorPrefix, string failureReason)
        {
            return failureReason == MatchUnavailableReason ? MatchUnavailableKey : errorPrefix + failureReason;
        }
    }
}
