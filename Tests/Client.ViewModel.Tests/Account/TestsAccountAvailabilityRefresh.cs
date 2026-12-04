using System;
using System.Threading.Tasks;

using Model.Session;
using NSubstitute;
using NUnit.Framework;
using ViewModel.Services;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    public sealed class TestsAccountAvailabilityRefresh
    {
        [TestCase(typeof(InvalidOperationException))]
        [TestCase(typeof(TimeoutException))]
        [TestCase(typeof(OperationCanceledException))]
        public async Task RefreshActiveViewAsync_TransientFailure_DoesNotEscapeAsync(Type failureType)
        {
            IFriendshipSession session = Substitute.For<IFriendshipSession>();
            Exception failure = (Exception)Activator.CreateInstance(failureType);
            Exception escapedFailure = null;
            using (var subscription = new AccountAvailabilitySubscription(session, IgnoreAccountDeletion,
                () => Task.FromException(failure)))
            {
                try
                {
                    await subscription.RefreshActiveViewAsync();
                }
                catch (SystemException ex)
                {
                    escapedFailure = ex;
                }

                Assert.That(escapedFailure, Is.Null);
            }
        }
        private static void IgnoreAccountDeletion(int accountUserId)
        {
        }
    }
}
