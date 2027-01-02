using System;

namespace Model.Session
{
    /// <summary>Identifies a local session generation without exporting its server-issued token.</summary>
    public sealed class AccountSessionInvalidatedEventArgs : EventArgs
    {
        public AccountSessionInvalidatedEventArgs(int accountUserId, long accountSessionVersion)
        {
            AccountUserId = accountUserId;
            AccountSessionVersion = accountSessionVersion;
        }

        public int AccountUserId { get; }

        public long AccountSessionVersion { get; }
    }
}
