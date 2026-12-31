using System;
using System.Configuration;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using IUserLoginCallback = Model.GameServices.IUserLoginCallback;
using UserContract = Model.GameServices.User;

namespace Client.Model.Tests.Authentication
{
    [TestFixture]
    [Timeout(5000)]
    public sealed class TestsAuthenticationClient
    {
        private const int UserId = 1;
        private const string Email = "pilot@example.com";
        private const string Password = "ExamplePassword1!";
        private readonly TimeSpan _responseTimeout = TimeSpan.FromSeconds(20);
        private ILoginRequestChannel _channel;
        private ILoggerService _logger;
        private IUserLoginCallback _callback;
        private TaskCompletionSource<bool> _sent;
        private TaskCompletionSource<bool> _deadline;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<ILoginRequestChannel>();
            _logger = Substitute.For<ILoggerService>();
            _sent = CreateSignal();
            _deadline = CreateSignal();
            _channel.ResponseTimeout.Returns(_responseTimeout);
            _channel.State.Returns(CommunicationState.Opened);
            _channel.OpenAsync().Returns(Task.CompletedTask);
            _channel.LoginAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(callInfo =>
            {
                _sent.TrySetResult(true);
                return Task.CompletedTask;
            });
        }

        [Test]
        public async Task IsLoginAnsweredAsync_CallbackArrives_ReturnsResponseAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _callback.LoginResult(true, string.Empty, CreateUser());
                bool hasResponse = await loginTask;

                Assert.That(hasResponse, Is.True);
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_CallbackArrives_PublishesUserAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                User publishedUser = null;
                client.LoginCompleted += (_, eventArgs) => publishedUser = eventArgs.User;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _callback.LoginResult(true, string.Empty, CreateUser());
                await loginTask;

                Assert.That(publishedUser.IdUser, Is.EqualTo(UserId));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_CallbackNeverArrives_ReportsTimeoutAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                AuthenticationErrorType? failure = null;
                client.ConnectionErrorOccurred += (sender, eventArgs) => failure = eventArgs.ErrorType;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _deadline.TrySetResult(true);
                await loginTask;

                Assert.That(failure, Is.EqualTo(AuthenticationErrorType.Timeout));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_DeadlineExpires_AbortsChannelAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                int abortCount = 0;
                _channel.When(channel => channel.Abort()).Do(callInfo => abortCount++);
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _deadline.TrySetResult(true);
                await loginTask;

                Assert.That(abortCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_ChannelFaults_ReportsConnectionFailureAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                AuthenticationErrorType? failure = null;
                client.ConnectionErrorOccurred += (sender, eventArgs) => failure = eventArgs.ErrorType;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _channel.Faulted += Raise.Event<EventHandler>(_channel, EventArgs.Empty);
                await loginTask;

                Assert.That(failure, Is.EqualTo(AuthenticationErrorType.ConnectionFailed));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_ChannelCloses_ReportsConnectionFailureAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                AuthenticationErrorType? failure = null;
                client.ConnectionErrorOccurred += (sender, eventArgs) => failure = eventArgs.ErrorType;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _channel.Closed += Raise.Event<EventHandler>(_channel, EventArgs.Empty);
                await loginTask;

                Assert.That(failure, Is.EqualTo(AuthenticationErrorType.ConnectionFailed));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_ClientDisposed_DiscardsPendingResponseAsync()
        {
            AuthenticationClient client = CreateClient();
            int responseCount = 0;
            client.LoginCompleted += (sender, eventArgs) => responseCount++;
            Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
            await _sent.Task;

            client.Dispose();
            _callback.LoginResult(true, string.Empty, CreateUser());
            await loginTask;

            Assert.That(responseCount, Is.Zero);
        }

        [Test]
        public async Task IsLoginAnsweredAsync_CallbackRepeats_PublishesOnceAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                int responseCount = 0;
                client.LoginCompleted += (sender, eventArgs) => responseCount++;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _callback.LoginResult(true, string.Empty, CreateUser());
                _callback.LoginResult(true, string.Empty, CreateUser());
                await loginTask;

                Assert.That(responseCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_AnotherAttemptIsPending_DoesNotCreateSecondChannelAsync()
        {
            int channelCount = 0;
            using (var client = new AuthenticationClient(_logger, callback =>
            {
                channelCount++;
                _callback = callback;
                return _channel;
            }, DelayAsync))
            {
                Task<bool> firstLogin = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                await client.IsLoginAnsweredAsync(Email, Password);
                _callback.LoginResult(true, string.Empty, CreateUser());
                await firstLogin;

                Assert.That(channelCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_OldCallbackArrivesDuringNewAttempt_IgnoresOldCallbackAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                int responseCount = 0;
                client.LoginCompleted += (sender, eventArgs) => responseCount++;
                Task<bool> firstLogin = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;
                IUserLoginCallback oldCallback = _callback;
                _deadline.TrySetResult(true);
                await firstLogin;
                _sent = CreateSignal();
                _deadline = CreateSignal();
                Task<bool> secondLogin = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                oldCallback.LoginResult(true, string.Empty, CreateUser());
                _callback.LoginResult(true, string.Empty, CreateUser());
                await secondLogin;

                Assert.That(responseCount, Is.EqualTo(1));
            }
        }

        [TestCase("Uri", AuthenticationErrorType.ClientConfigurationInvalid)]
        [TestCase("Configuration", AuthenticationErrorType.ClientConfigurationInvalid)]
        [TestCase("InvalidOperation", AuthenticationErrorType.ClientConfigurationInvalid)]
        [TestCase("Security", AuthenticationErrorType.ClientConfigurationInvalid)]
        [TestCase("Cryptography", AuthenticationErrorType.ClientConfigurationInvalid)]
        [TestCase("Timeout", AuthenticationErrorType.Timeout)]
        [TestCase("Communication", AuthenticationErrorType.CommunicationError)]
        [TestCase("Endpoint", AuthenticationErrorType.ConnectionFailed)]
        public async Task IsLoginAnsweredAsync_ChannelCreationFails_ReportsSpecificFailureAsync(string failureName,
            AuthenticationErrorType expectedFailure)
        {
            using (var client = new AuthenticationClient(_logger, callback => FailChannelCreation(failureName),
                DelayAsync))
            {
                AuthenticationErrorType? failure = null;
                client.ConnectionErrorOccurred += (sender, eventArgs) => failure = eventArgs.ErrorType;

                await client.IsLoginAnsweredAsync(Email, Password);

                Assert.That(failure, Is.EqualTo(expectedFailure));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_ServiceRejectsCredentials_PreservesRejectionAsync()
        {
            using (AuthenticationClient client = CreateClient())
            {
                string responseMessage = null;
                client.LoginCompleted += (sender, eventArgs) => responseMessage = eventArgs.Message;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _callback.LoginResult(false, "Invalid email or password.", null);
                await loginTask;

                Assert.That(responseMessage, Is.EqualTo("Invalid email or password."));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_OpeningStalls_DeadlineEndsAttemptAsync()
        {
            var opening = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var openingStarted = CreateSignal();
            _channel.OpenAsync().Returns(callInfo =>
            {
                openingStarted.TrySetResult(true);
                return opening.Task;
            });
            _channel.When(channel => channel.Abort()).Do(callInfo =>
                opening.TrySetException(new CommunicationObjectAbortedException()));
            using (AuthenticationClient client = CreateClient())
            {
                AuthenticationErrorType? failure = null;
                client.ConnectionErrorOccurred += (sender, eventArgs) => failure = eventArgs.ErrorType;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await openingStarted.Task;

                _deadline.TrySetResult(true);
                await loginTask;

                Assert.That(failure, Is.EqualTo(AuthenticationErrorType.Timeout));
            }
        }

        [Test]
        public async Task IsLoginAnsweredAsync_SendingStalls_DeadlineEndsAttemptAsync()
        {
            var sending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _channel.LoginAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(callInfo =>
            {
                _sent.TrySetResult(true);
                return sending.Task;
            });
            _channel.When(channel => channel.Abort()).Do(callInfo =>
                sending.TrySetException(new CommunicationObjectAbortedException()));
            using (AuthenticationClient client = CreateClient())
            {
                AuthenticationErrorType? failure = null;
                client.ConnectionErrorOccurred += (sender, eventArgs) => failure = eventArgs.ErrorType;
                Task<bool> loginTask = client.IsLoginAnsweredAsync(Email, Password);
                await _sent.Task;

                _deadline.TrySetResult(true);
                await loginTask;

                Assert.That(failure, Is.EqualTo(AuthenticationErrorType.Timeout));
            }
        }

        [Test]
        public void IsLoginAnsweredAsync_ProgrammingDefect_PropagatesDefect()
        {
            using (var client = new AuthenticationClient(_logger, callback => throw new NullReferenceException(),
                DelayAsync))
            {
                AsyncTestDelegate operation = async () => await client.IsLoginAnsweredAsync(Email, Password);

                AsyncTestDelegate executeAsync = operation;

                Assert.ThrowsAsync<NullReferenceException>(executeAsync);
            }
        }

        private AuthenticationClient CreateClient()
        {
            return new AuthenticationClient(_logger, callback =>
            {
                _callback = callback;
                return _channel;
            }, DelayAsync);
        }

        private async Task DelayAsync(TimeSpan responseTimeout, CancellationToken cancellationToken)
        {
            Task canceledDelay = Task.Delay(Timeout.Infinite, cancellationToken);
            Task completedDelay = await Task.WhenAny(_deadline.Task, canceledDelay);
            await completedDelay;
        }

        private static TaskCompletionSource<bool> CreateSignal()
        {
            return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private static UserContract CreateUser()
        {
            return new UserContract
            {
                IdUser = UserId,
                Username = "Pilot",
                AccountSessionToken = "test-token"
            };
        }

        private static ILoginRequestChannel FailChannelCreation(string failureName)
        {
            switch (failureName)
            {
                case "Uri":
                    throw new UriFormatException();
                case "Configuration":
                    throw new ConfigurationErrorsException();
                case "InvalidOperation":
                    throw new InvalidOperationException();
                case "Security":
                    throw new SecurityException();
                case "Cryptography":
                    throw new CryptographicException();
                case "Timeout":
                    throw new TimeoutException();
                case "Communication":
                    throw new CommunicationException();
                default:
                    throw new EndpointNotFoundException();
            }
        }
    }
}
