namespace Model.Session
{
    /// <summary>Captures request ownership; the token remains internal to the client transport layer.</summary>
    public sealed class AccountSessionSnapshot
    {
        internal AccountSessionSnapshot(int accountUserId, long accountSessionVersion, string accountSessionToken)
        {
            AccountUserId = accountUserId;
            AccountSessionVersion = accountSessionVersion;
            AccountSessionToken = accountSessionToken;
        }

        public int AccountUserId { get; }

        public long AccountSessionVersion { get; }

        internal string AccountSessionToken { get; }
    }
}
