using System;
using System.Threading.Tasks;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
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
            using (var subscription = new AccountAvailabilitySubscription(session,
                new AccountAvailabilityHandlerContext
                {
                    InvalidateAccount = IgnoreAccountDeletion,
                    RefreshAsync = () => Task.FromException(failure)
                }, Substitute.For<ILoggerService>()))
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

        [Test]
        public async Task RefreshActiveViewAsync_TransientFailure_LogsWarningAsync()
        {
            IFriendshipSession session = Substitute.For<IFriendshipSession>();
            ILoggerService logger = Substitute.For<ILoggerService>();
            Exception failure = new TimeoutException();
            int warningCount = 0;
            logger.When(service => service.Warning(Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => warningCount++);
            using (var subscription = new AccountAvailabilitySubscription(session,
                new AccountAvailabilityHandlerContext
                {
                    InvalidateAccount = IgnoreAccountDeletion,
                    RefreshAsync = () => Task.FromException(failure)
                }, logger))
            {
                await subscription.RefreshActiveViewAsync();

                Assert.That(warningCount, Is.EqualTo(1));
            }
        }

        private static void IgnoreAccountDeletion(int accountUserId)
        {
        }
    }
}
