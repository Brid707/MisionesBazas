using System;

namespace Model.Session
{
    public sealed class AccountDeletedEventArgs : EventArgs
    {
        public AccountDeletedEventArgs(int accountUserId)
        {
            AccountUserId = accountUserId;
        }

        public int AccountUserId { get; }
    }
}
