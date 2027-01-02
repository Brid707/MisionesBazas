using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.ProfileImageService;
using Model.Security;
using Model.Session;
using ProfileImages;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>
    /// Bounds and reuses profile image downloads while recovering missed server notifications.
    /// </summary>
    public sealed class ProfileImageCache : IProfileImageCache
    {
        private const int MaximumCachedPlayers = ProfileImageLimitPolicy.MaximumRequestedPlayers;
        private const int MaximumConcurrentRefreshes = 1;
        private const int RefreshIntervalSeconds = 30;
        private const int CacheValidationMinutes = 1;
        private const int AllPlayersRefreshOwnerId = 0;
        private const string UploadedRefreshDeferredTemplate =
            "Uploaded profile image display refresh deferred: {FailureCode}.";
        private const string RevalidationDeferredTemplate =
            "Profile image revalidation deferred: {FailureCode}.";
        private const string BackgroundRefreshDeferredTemplate =
            "Profile image refresh deferred: {FailureCode}.";

        private readonly IProfileImageClient _profileImageClient;
        private readonly ILoggerService _logger;
        private readonly object _entryLock = new object();
        private readonly SemaphoreSlim _refreshGate =
            new SemaphoreSlim(MaximumConcurrentRefreshes, MaximumConcurrentRefreshes);
        private readonly Dictionary<int, ProfileImageCacheEntry> _entries =
            new Dictionary<int, ProfileImageCacheEntry>();
        private IAccountAvailability _accountAvailability;
        private readonly Timer _refreshTimer;
        private int _isRefreshScheduled;
        private bool _isDisposed;

        public ProfileImageCache(IProfileImageClient profileImageClient, ILoggerService logger)
        {
            _logger = logger;
            _profileImageClient = profileImageClient;
            _profileImageClient.ProfileImageChanged += OnServerImageChanged;
            _refreshTimer = new Timer(_ => ScheduleRefresh(), null, TimeSpan.FromSeconds(RefreshIntervalSeconds),
                TimeSpan.FromSeconds(RefreshIntervalSeconds));
        }

        public event EventHandler<ProfileImageChangedEventArgs> ProfileImageChanged;

        public void ObserveAccountAvailability(IAccountAvailability availability)
        {
            if (_accountAvailability != null)
            {
                _accountAvailability.AccountDeleted -= OnAccountDeleted;
            }
            _accountAvailability = availability;
            _accountAvailability.AccountDeleted += OnAccountDeleted;
        }

        private void OnAccountDeleted(object sender, AccountDeletedEventArgs e)
        {
            lock (_entryLock)
            {
                if (_entries.TryGetValue(e.AccountUserId, out ProfileImageCacheEntry entry))
                {
                    entry.ImageBytes = null;
                    entry.ProfileImageId = Guid.Empty;
                }
            }
            ProfileImageChanged?.Invoke(this, new ProfileImageChangedEventArgs(e.AccountUserId));
        }

        public void RegisterPlayer(int profileOwnerUserId)
        {
            if (profileOwnerUserId > 0)
            {
                lock (_entryLock)
                {
                    EnsureCacheEntry(profileOwnerUserId).ReferenceCount++;
                }
            }
        }

        private ProfileImageCacheEntry EnsureCacheEntry(int ownerId)
        {
            if (!_entries.TryGetValue(ownerId, out ProfileImageCacheEntry entry))
            {
                if (_entries.Count >= MaximumCachedPlayers)
                {
                    int unusedOwnerId = _entries.FirstOrDefault(pair => pair.Value.ReferenceCount == 0).Key;
                    if (unusedOwnerId == 0)
                    {
                        throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.ImageServiceBusy);
                    }
                    _entries.Remove(unusedOwnerId);
                }
                entry = new ProfileImageCacheEntry();
                _entries.Add(ownerId, entry);
            }
            return entry;
        }

        public void UnregisterPlayer(int profileOwnerUserId)
        {
            lock (_entryLock)
            {
                if (_entries.TryGetValue(profileOwnerUserId, out ProfileImageCacheEntry entry))
                {
                    entry.ReferenceCount = Math.Max(0, entry.ReferenceCount - 1);
                }
            }
        }

        public async Task<byte[]> LoadProfileImageAsync(int profileOwnerUserId)
        {
            byte[] imageBytes = null;
            if (profileOwnerUserId > 0 && !_isDisposed)
            {
                await _refreshGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    bool shouldRefresh;
                    lock (_entryLock)
                    {
                        shouldRefresh = EnsureCacheEntry(profileOwnerUserId).LastValidatedAtUtc <
                            DateTime.UtcNow.AddMinutes(-CacheValidationMinutes);
                    }
                    if (shouldRefresh)
                    {
                        await RevalidateImagesAsync(profileOwnerUserId).ConfigureAwait(false);
                    }
                    lock (_entryLock)
                    {
                        imageBytes = _accountAvailability?.IsAccountDeleted(profileOwnerUserId) == true
                            ? null : EnsureCacheEntry(profileOwnerUserId).ImageBytes;
                    }
                }
                finally
                {
                    _refreshGate.Release();
                }
            }
            return imageBytes;
        }

        private async Task RevalidateImagesAsync(int profileOwnerUserId)
        {
            try
            {
                await RefreshActiveImagesAsync(profileOwnerUserId).ConfigureAwait(false);
            }
            catch (ProfileImageOperationException ex)
            {
                // The image already downloaded stays visible and is validated again on the next load.
                _logger.Warning(RevalidationDeferredTemplate, ex.FailureCode);
            }
        }

        public async Task ChangeOwnProfileImageAsync(byte[] selectedProfileImageBytes)
        {
            using (var requestScope = new AccountSessionRequestScope(UserSession.Current))
            {
                await _refreshGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (!requestScope.CanSendRequest)
                    {
                        throw new ProfileImageOperationException(
                            ProfileImageFailureCodeCatalog.AuthenticationRequired);
                    }
                    PlayerProfileImageReference changedImage =
                        await _profileImageClient.ChangeOwnProfileImageAsync(selectedProfileImageBytes)
                            .ConfigureAwait(false);
                    lock (_entryLock)
                    {
                        EnsureCacheEntry(changedImage.ProfileOwnerUserId).LastValidatedAtUtc = DateTime.MinValue;
                    }
                    try
                    {
                        await RefreshActiveImagesAsync(changedImage.ProfileOwnerUserId).ConfigureAwait(false);
                    }
                    catch (ProfileImageOperationException ex)
                    {
                        _logger.Warning(UploadedRefreshDeferredTemplate, ex.FailureCode);
                    }
                }
                finally
                {
                    _refreshGate.Release();
                }
            }
        }

        private async Task RefreshActiveImagesAsync(int requestedOwnerId)
        {
            int[] activeOwnerIds;
            lock (_entryLock)
            {
                activeOwnerIds = _entries.Where(pair => pair.Value.ReferenceCount > 0 || pair.Key == requestedOwnerId)
                    .Select(pair => pair.Key).ToArray();
            }
            if (!_isDisposed && activeOwnerIds.Length > 0)
            {
                await _profileImageClient.SubscribeProfileImageChangesAsync(activeOwnerIds).ConfigureAwait(false);
                PlayerProfileImageReference[] references =
                    await _profileImageClient.GetPlayerProfileImagesAsync(activeOwnerIds).ConfigureAwait(false);
                foreach (PlayerProfileImageReference reference in references)
                {
                    await RefreshImageContentAsync(reference).ConfigureAwait(false);
                }
            }
        }

        private async Task RefreshImageContentAsync(PlayerProfileImageReference reference)
        {
            ProfileImageCacheEntry entry;
            lock (_entryLock)
            {
                entry = EnsureCacheEntry(reference.ProfileOwnerUserId);
            }
            bool hasChanged = entry.ProfileImageId != reference.ProfileImageId;
            byte[] imageBytes = entry.ImageBytes;
            if (hasChanged && reference.ProfileImageId != Guid.Empty)
            {
                ProfileImageContent content = await _profileImageClient.GetProfileImageAsync(reference.ProfileImageId)
                    .ConfigureAwait(false);
                if (content.NormalizedProfileImageBytes == null || content.NormalizedProfileImageBytes.Length >
                    ProfileImageLimitPolicy.MaximumStoredImageBytes)
                {
                    throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.InvalidStoredImage);
                }
                imageBytes = content.NormalizedProfileImageBytes;
            }
            lock (_entryLock)
            {
                entry.ProfileImageId = reference.ProfileImageId;
                entry.ImageBytes = reference.ProfileImageId == Guid.Empty ||
                    _accountAvailability?.IsAccountDeleted(reference.ProfileOwnerUserId) == true ? null : imageBytes;
                entry.LastValidatedAtUtc = DateTime.UtcNow;
            }
            if (hasChanged)
            {
                ProfileImageChanged?.Invoke(this, new ProfileImageChangedEventArgs(reference.ProfileOwnerUserId));
            }
        }

        private void OnServerImageChanged(object sender, ProfileImageChangedEventArgs e)
        {
            int profileOwnerUserId = e.ProfileOwnerUserId;
            lock (_entryLock)
            {
                if (_entries.TryGetValue(profileOwnerUserId, out ProfileImageCacheEntry entry))
                {
                    entry.LastValidatedAtUtc = DateTime.MinValue;
                }
            }
            ScheduleRefresh();
        }

        private void ScheduleRefresh()
        {
            if (!_isDisposed && Interlocked.CompareExchange(ref _isRefreshScheduled, 1, 0) == 0)
            {
                _ = RefreshInBackgroundAsync();
            }
        }

        private async Task RefreshInBackgroundAsync()
        {
            await _refreshGate.WaitAsync().ConfigureAwait(false);
            try
            {
                await RefreshActiveImagesAsync(AllPlayersRefreshOwnerId).ConfigureAwait(false);
            }
            catch (ProfileImageOperationException ex)
            {
                _logger.Warning(BackgroundRefreshDeferredTemplate, ex.FailureCode);
            }
            finally
            {
                _refreshGate.Release();
                Interlocked.Exchange(ref _isRefreshScheduled, 0);
            }
        }

        public void Dispose()
        {
            if (_accountAvailability != null)
            {
                _accountAvailability.AccountDeleted -= OnAccountDeleted;
            }
            _isDisposed = true;
            _refreshTimer.Dispose();
            _profileImageClient.ProfileImageChanged -= OnServerImageChanged;
            _ = CloseClientAsync();
        }

        private async Task CloseClientAsync()
        {
            await _refreshGate.WaitAsync().ConfigureAwait(false);
            try
            {
                _profileImageClient.Dispose();
            }
            finally
            {
                _refreshGate.Release();
            }
        }
    }
}
