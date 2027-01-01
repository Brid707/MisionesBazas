namespace Application.Ports
{
    /// <summary>
    /// Issues and resolves application sessions without trusting client-supplied account identifiers.
    /// </summary>
    public interface IAuthenticatedAccountSessionRegistry
    {
        string CreateAccountSession(int accountUserId, string username);

        int ResolveAccountUserId(string accountSessionToken);

        /// <summary>Finds the username captured at sign-in, without querying storage.</summary>
        /// <param name="accountUserId">The account to look up.</param>
        /// <returns>The username, or null without an active session.</returns>
        string FindActiveUsername(int accountUserId);

        void RevokeAccountSessions(int accountUserId);
    }
}
