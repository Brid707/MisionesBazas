using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Model.Services;

namespace ViewModel.Services
{
    /// <summary>Preserves visible social data and reports each storage outage once per active view.</summary>
    public sealed class SocialQueryFeedback
    {
        private readonly IDialogService _dialogs;
        private readonly Func<bool> _canApply;
        private readonly int _unavailableMessageCode;
        private bool _hasUnavailableStorage;

        public SocialQueryFeedback(IDialogService dialogs, Func<bool> canApply, int unavailableMessageCode)
        {
            _dialogs = dialogs;
            _canApply = canApply;
            _unavailableMessageCode = unavailableMessageCode;
        }

        public bool HasUnavailableStorage => _hasUnavailableStorage;

        /// <summary>Applies current-view results and handles only the known storage failure.</summary>
        /// <typeparam name="TItem">The kind of item already returned by the social client.</typeparam>
        /// <param name="query">The existing asynchronous list query.</param>
        /// <param name="apply">Updates the visible collection while its session remains current.</param>
        /// <returns>A task that completes after the query and its presentation outcome.</returns>
        public async Task LoadAsync<TItem>(Func<Task<IList<TItem>>> query, Action<IList<TItem>> apply)
        {
            if (_canApply())
            {
                await LoadActiveViewAsync(query, apply);
            }
        }

        private async Task LoadActiveViewAsync<TItem>(Func<Task<IList<TItem>>> query, Action<IList<TItem>> apply)
        {
            try
            {
                IList<TItem> items = await query();
                if (_canApply())
                {
                    if (items != null)
                    {
                        _hasUnavailableStorage = false;
                    }
                    apply(items);
                }
            }
            catch (SocialQueryUnavailableException)
            {
                // The server recorded the storage failure; this view reports only its bounded public outcome.
                ShowUnavailableOnce();
            }
        }

        private void ShowUnavailableOnce()
        {
            if (_canApply() && !_hasUnavailableStorage)
            {
                _hasUnavailableStorage = true;
                _dialogs?.ShowWarning(_unavailableMessageCode);
            }
        }
    }
}
