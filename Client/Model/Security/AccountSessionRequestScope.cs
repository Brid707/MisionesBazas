using System;
using System.Threading;

using Model.Session;

namespace Model.Security
{
    /// <summary>Pins the header and response ownership to one session across asynchronous WCF continuations.</summary>
    internal sealed class AccountSessionRequestScope : IDisposable
    {
        private static readonly AsyncLocal<AccountSessionRequestScope> ActiveScope =
            new AsyncLocal<AccountSessionRequestScope>();
        private readonly IUserSession _session;
        private readonly AccountSessionRequestScope _previous;
        private readonly AccountSessionSnapshot _snapshot;

        internal AccountSessionRequestScope(IUserSession session)
        {
            _session = session;
            _snapshot = session.CaptureAccountSession();
            _previous = ActiveScope.Value;
            ActiveScope.Value = this;
        }

        internal static AccountSessionRequestScope Current => ActiveScope.Value;

        internal string AccountSessionToken => _snapshot.AccountSessionToken;

        internal bool CanSendRequest => !_session.IsAccountSessionInvalidated &&
            _session.AccountSessionVersion == _snapshot.AccountSessionVersion;

        internal void InvalidateSession()
        {
            _session.HasInvalidatedSession(new AccountSessionInvalidatedEventArgs(_snapshot.AccountUserId,
                _snapshot.AccountSessionVersion));
        }

        public void Dispose()
        {
            ActiveScope.Value = _previous;
        }
    }
}
