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
            IAccountAvailability availability = Substitute.For<IAccountAvailability>();
            Exception failure = (Exception)Activator.CreateInstance(failureType);
            using (var subscription = new AccountAvailabilitySubscription(availability,
                new AccountAvailabilityHandlerContext
                {
                    InvalidateAccount = IgnoreAccountDeletion,
                    RefreshAsync = () => Task.FromException(failure)
                }, Substitute.For<ILoggerService>()))
            {
                Task refreshTask = subscription.RefreshActiveViewAsync();
                await Task.WhenAny(refreshTask);

                Assert.That(refreshTask.Status, Is.EqualTo(TaskStatus.RanToCompletion));
            }
        }

        [Test]
        public async Task RefreshActiveViewAsync_TransientFailure_LogsWarningAsync()
        {
            IAccountAvailability availability = Substitute.For<IAccountAvailability>();
            ILoggerService logger = Substitute.For<ILoggerService>();
            Exception failure = new TimeoutException();
            int warningCount = 0;
            logger.When(service => service.Warning(Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => warningCount++);
            using (var subscription = new AccountAvailabilitySubscription(availability,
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
