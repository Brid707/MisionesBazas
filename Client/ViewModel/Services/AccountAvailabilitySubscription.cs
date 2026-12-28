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
        private readonly ILoggerService _logger;
        private readonly Action<int> _invalidateAccount;
        private readonly SynchronizationContext _uiContext;
        private readonly Func<Task> _refreshAsync;
        private readonly Timer _refreshTimer;
        private int _isRefreshScheduled;
        private bool _isDisposed;

        public AccountAvailabilitySubscription(IFriendshipSession session,
            AccountAvailabilityHandlerContext handlers, ILoggerService logger)
        {
            _availability = session as IAccountAvailability;
            _logger = logger;
            _invalidateAccount = handlers.InvalidateAccount;
            _uiContext = SynchronizationContext.Current;
            _refreshAsync = handlers.RefreshAsync;
            if (_uiContext != null && _refreshAsync != null)
            {
                _refreshTimer = new Timer(ScheduleRefresh, null, TimeSpan.FromSeconds(RefreshIntervalSeconds),
                    TimeSpan.FromSeconds(RefreshIntervalSeconds));
            }
            if (_availability != null)
            {
                _availability.AccountDeleted += OnAccountDeleted;
            }
        }

        public bool IsDisposed => _isDisposed;

        public bool IsAccountDeleted(int accountUserId)
        {
            return _availability?.IsAccountDeleted(accountUserId) == true;
        }

        private void ScheduleRefresh(object state)
        {
            if (!_isDisposed && Interlocked.CompareExchange(ref _isRefreshScheduled, 1, 0) == 0)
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
                if (!_isDisposed && _refreshAsync != null)
                {
                    await _refreshAsync();
                }
            }
            catch (TimeoutException ex)
            {
                ReportRefreshFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                ReportRefreshFailure(ex);
            }
            catch (OperationCanceledException ex)
            {
                ReportRefreshFailure(ex);
            }
            finally
            {
                Interlocked.Exchange(ref _isRefreshScheduled, 0);
            }
        }

        private void ReportRefreshFailure(Exception failure)
        {
            _logger.Warning(LogRefreshDeferred, failure.GetType().Name);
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
            if (!_isDisposed && state is int accountUserId)
            {
                _invalidateAccount(accountUserId);
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _refreshTimer?.Dispose();
            if (_availability != null)
            {
                _availability.AccountDeleted -= OnAccountDeleted;
            }
        }
    }
}
