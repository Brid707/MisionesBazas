using System;
using System.Threading;
using System.Threading.Tasks;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace ViewModel.Services
{
    /// <summary>Marshals deletion notifications and rejects stale data using the shared session tombstones.</summary>
    public sealed class AccountAvailabilitySubscription : IDisposable
    {
        private const int RefreshIntervalSeconds = 30;
        private const string LogRefreshDeferred = "Account view refresh deferred ({ExceptionType}).";

        private readonly IAccountAvailability _availability;
        private readonly IUserSession _userSession;
        private readonly long _accountSessionVersion;
        private readonly ILoggerService _logger;
        private readonly Action<int> _invalidateAccount;
        private readonly Action _invalidateSession;
        private readonly SynchronizationContext _uiContext;
        private readonly Func<Task> _refreshAsync;
        private readonly Timer _refreshTimer;
        private int _isRefreshScheduled;
        private bool _isDisposed;

        public AccountAvailabilitySubscription(IAccountAvailability availability,
            AccountAvailabilityHandlerContext handlers, ILoggerService logger)
        {
            _availability = availability;
            _userSession = handlers.UserSession ?? UserSession.Current;
            _accountSessionVersion = _userSession.AccountSessionVersion;
            _userSession.AccountSessionInvalidated += OnAccountSessionInvalidated;
            _logger = logger;
            _invalidateAccount = handlers.InvalidateAccount;
            _invalidateSession = handlers.InvalidateSession;
            _uiContext = SynchronizationContext.Current;
            _refreshAsync = handlers.RefreshAsync;
            if (CanUseSession && _uiContext != null && _refreshAsync != null)
            {
                _refreshTimer = new Timer(ScheduleRefresh, null, TimeSpan.FromSeconds(RefreshIntervalSeconds),
                    TimeSpan.FromSeconds(RefreshIntervalSeconds));
            }
            _availability.AccountDeleted += OnAccountDeleted;
        }

        public bool IsDisposed => _isDisposed;

        public bool CanUseSession => !_isDisposed && !_userSession.IsAccountSessionInvalidated &&
            _userSession.AccountSessionVersion == _accountSessionVersion;

        public bool IsAccountDeleted(int accountUserId)
        {
            return _availability.IsAccountDeleted(accountUserId);
        }

        private void ScheduleRefresh(object state)
        {
            if (CanUseSession && Interlocked.CompareExchange(ref _isRefreshScheduled, 1, 0) == 0)
            {
                _uiContext.Post(RefreshOnUiThread, null);
            }
        }

        private void RefreshOnUiThread(object state)
        {
            _ = RefreshActiveViewAsync();
        }

        public async Task RefreshActiveViewAsync()
        {
            try
            {
                if (CanUseSession && _refreshAsync != null)
                {
                    await _refreshAsync();
                }
            }
            catch (TimeoutException ex)
            {
                ReportRefreshFailure(ex.GetType().Name);
            }
            catch (InvalidOperationException ex)
            {
                ReportRefreshFailure(ex.GetType().Name);
            }
            catch (OperationCanceledException ex)
            {
                ReportRefreshFailure(ex.GetType().Name);
            }
            finally
            {
                Interlocked.Exchange(ref _isRefreshScheduled, 0);
            }
        }

        private void ReportRefreshFailure(string exceptionType)
        {
            _logger.Warning(LogRefreshDeferred, exceptionType);
        }

        private void OnAccountDeleted(object sender, AccountDeletedEventArgs e)
        {
            if (_uiContext != null && SynchronizationContext.Current != _uiContext)
            {
                _uiContext.Post(ApplyDeletion, e.AccountUserId);
            }
            else
            {
                ApplyDeletion(e.AccountUserId);
            }
        }

        private void ApplyDeletion(object state)
        {
            if (CanUseSession && state is int accountUserId)
            {
                _invalidateAccount(accountUserId);
            }
        }

        private void OnAccountSessionInvalidated(object sender, AccountSessionInvalidatedEventArgs e)
        {
            if (e.AccountSessionVersion == _accountSessionVersion)
            {
                Dispose();
                if (_uiContext != null)
                {
                    _uiContext.Post(_ => _invalidateSession?.Invoke(), null);
                }
                else
                {
                    _invalidateSession?.Invoke();
                }
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _refreshTimer?.Dispose();
            _availability.AccountDeleted -= OnAccountDeleted;
            _userSession.AccountSessionInvalidated -= OnAccountSessionInvalidated;
        }
    }
}
