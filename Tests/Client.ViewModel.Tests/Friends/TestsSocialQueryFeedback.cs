using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Constants;
using ViewModel.Services;

namespace Client.ViewModel.Tests.Friends
{
    /// <summary>Verifies preserved social lists, bounded warnings and stale-view protection.</summary>
    [TestFixture]
    public sealed class TestsSocialQueryFeedback
    {
        private IDialogService _dialogs;
        private SocialQueryFeedback _feedback;
        private bool _canApply;

        [SetUp]
        public void SetUp()
        {
            _dialogs = Substitute.For<IDialogService>();
            _canApply = true;
            _feedback = new SocialQueryFeedback(_dialogs, () => _canApply, MessageCode.FriendsStorageUnavailable);
        }

        [Test]
        public async Task LoadAsync_RepeatedStorageFailure_ShowsOneWarningAsync()
        {
            await _feedback.LoadAsync<int>(ReadUnavailableAsync, IgnoreItems);

            await _feedback.LoadAsync<int>(ReadUnavailableAsync, IgnoreItems);

            _dialogs.Received(1).ShowWarning(MessageCode.FriendsStorageUnavailable);
        }

        [Test]
        public async Task LoadAsync_StorageFailure_PreservesVisibleItemsAsync()
        {
            IList<int> visible = new[] { 42 };

            await _feedback.LoadAsync<int>(ReadUnavailableAsync, items => visible = items);

            Assert.That(visible, Is.EqualTo(new[] { 42 }));
        }

        [Test]
        public async Task LoadAsync_Recovery_UpdatesVisibleItemsAsync()
        {
            await _feedback.LoadAsync<int>(ReadUnavailableAsync, IgnoreItems);
            IList<int> visible = new[] { 42 };

            await _feedback.LoadAsync(() => Task.FromResult<IList<int>>(new[] { 84 }), items => visible = items);

            Assert.That(visible, Is.EqualTo(new[] { 84 }));
        }

        [Test]
        public async Task LoadAsync_NewOutageAfterRecovery_NotifiesAgainAsync()
        {
            await _feedback.LoadAsync<int>(ReadUnavailableAsync, IgnoreItems);
            await _feedback.LoadAsync(() => Task.FromResult<IList<int>>(Array.Empty<int>()), IgnoreItems);

            await _feedback.LoadAsync<int>(ReadUnavailableAsync, IgnoreItems);

            _dialogs.Received(2).ShowWarning(MessageCode.FriendsStorageUnavailable);
        }

        [Test]
        public async Task LoadAsync_LateStorageFailure_DoesNotNotifyOldViewAsync()
        {
            var pending = new TaskCompletionSource<IList<int>>();
            Task refresh = _feedback.LoadAsync(() => pending.Task, IgnoreItems);
            _canApply = false;

            pending.SetException(new SocialQueryUnavailableException());
            await refresh;

            Assert.That(_dialogs.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task LoadAsync_InactiveView_DoesNotQueryAsync()
        {
            _canApply = false;
            int queries = 0;

            await _feedback.LoadAsync(() =>
            {
                queries++;
                return Task.FromResult<IList<int>>(Array.Empty<int>());
            }, IgnoreItems);

            Assert.That(queries, Is.Zero);
        }

        [Test]
        public async Task LoadAsync_SuccessfulEmptyQuery_ClearsVisibleItemsAsync()
        {
            IList<int> visible = new[] { 42 };

            await _feedback.LoadAsync(() => Task.FromResult<IList<int>>(Array.Empty<int>()), items => visible = items);

            Assert.That(visible, Is.Empty);
        }

        [Test]
        public async Task LoadAsync_TransportUnavailable_DoesNotMislabelStorageAsync()
        {
            bool hasApplied = false;

            await _feedback.LoadAsync(() => Task.FromResult<IList<int>>(null), _ => hasApplied = true);

            Assert.That(hasApplied, Is.True);
        }

        private static Task<IList<int>> ReadUnavailableAsync()
        {
            return Task.FromException<IList<int>>(new SocialQueryUnavailableException());
        }

        private static void IgnoreItems(IList<int> items)
        {
        }
    }
}
