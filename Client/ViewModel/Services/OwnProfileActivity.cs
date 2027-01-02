using System;
using System.Threading;
using Model.Session;

namespace ViewModel.Services
{
    /// <summary>Pins own-profile operations to the account and visible-page generation that started them.</summary>
    public sealed class OwnProfileActivity
    {
        private readonly IUserSession _session;
        private readonly long _sessionVersion;
        private readonly int _accountUserId;
        private readonly SynchronizationContext _uiContext;
        private long _version;
        private volatile bool _isActive;

        public OwnProfileActivity(IUserSession session)
        {
            _session = session;
            _sessionVersion = session.AccountSessionVersion;
            _accountUserId = session.CurrentUser?.IdUser ?? 0;
            AccountSessionToken = session.CurrentUser?.AccountSessionToken;
            _uiContext = SynchronizationContext.Current;
            Activate();
        }

        public string AccountSessionToken { get; }

        public long Version => Interlocked.Read(ref _version);

        public bool IsRegisteredAccount => _accountUserId > 0 && !string.IsNullOrWhiteSpace(AccountSessionToken);

        public bool IsCurrentAccount => IsRegisteredAccount && IsSameSession();

        public bool CanUseAccount => _isActive && IsCurrentAccount;

        public event EventHandler Invalidated;

        public void Activate()
        {
            if (!_isActive && IsSameSession())
            {
                _isActive = true;
                _session.AccountSessionInvalidated += OnSessionInvalidated;
            }
        }

        public void Deactivate()
        {
            _isActive = false;
            Interlocked.Increment(ref _version);
            _session.AccountSessionInvalidated -= OnSessionInvalidated;
        }

        public bool CanApply(long version)
        {
            return Version == version && CanUseAccount;
        }

        public void RejectAccess()
        {
            if (CanUseAccount)
            {
                _session.HasInvalidatedSession(new AccountSessionInvalidatedEventArgs(_accountUserId,
                    _sessionVersion));
            }
        }

        private bool IsSameSession()
        {
            return !_session.IsAccountSessionInvalidated && _session.AccountSessionVersion == _sessionVersion &&
                _session.CurrentUser?.IdUser == _accountUserId && string.Equals(
                    _session.CurrentUser?.AccountSessionToken, AccountSessionToken, StringComparison.Ordinal);
        }

        private void OnSessionInvalidated(object sender, AccountSessionInvalidatedEventArgs e)
        {
            if (e.AccountSessionVersion == _sessionVersion && e.AccountUserId == _accountUserId)
            {
                Deactivate();
                if (_uiContext != null && SynchronizationContext.Current != _uiContext)
                {
                    _uiContext.Post(_ => Invalidated?.Invoke(this, EventArgs.Empty), null);
                }
                else
                {
                    Invalidated?.Invoke(this, EventArgs.Empty);
                }
            }
        }
    }
}
