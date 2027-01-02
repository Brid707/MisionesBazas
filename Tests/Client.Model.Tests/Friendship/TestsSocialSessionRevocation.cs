using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Threading;
using System.Threading.Tasks;

using Model.Security;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using FriendContract = Model.IFriendShipService.Friend;
using FriendsFault = Model.IFriendShipService.FriendshipOperationResult;
using FriendsReason = Model.IFriendShipService.FriendshipFailureReason;
using IFriendshipServiceCallback = Model.IFriendShipService.IFriendshipServiceCallback;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsSocialSessionRevocation
    {
        private const int AccountUserId = 101;
        private IFriendshipServiceClient _connection;
        private FriendshipClient _client;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = AccountUserId,
                AccountSessionToken = "fixture-account-session"
            });
            _connection = Substitute.For<IFriendshipServiceClient>();
            _connection.State.Returns(CommunicationState.Opened);
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(
                Task.FromException<FriendContract[]>(new FaultException("AccountSessionRequired")));
            IFriendshipServiceClientFactory factory = Substitute.For<IFriendshipServiceClientFactory>();
            factory.CreateServiceClient(Arg.Any<IFriendshipServiceCallback>()).Returns(_connection);
            _logger = Substitute.For<ILoggerService>();
            _client = new FriendshipClient(_logger, factory);
        }

        [TearDown]
        public void TearDown()
        {
            _client.Dispose();
            UserSession.Current.ClearSession();
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_SessionRevoked_DoesNotSendAnotherQueryAsync()
        {
            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(_connection.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                nameof(IFriendshipServiceClient.GetFriendsListByUserIdAsync)), Is.EqualTo(1));
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_SessionRevoked_DoesNotReportConnectionFailureAsync()
        {
            int connectionErrors = 0;
            _client.ConnectionErrorOccurred += (_, __) => connectionErrors++;

            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(connectionErrors, Is.Zero);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_SessionRevoked_DoesNotReturnEmptySuccessAsync()
        {
            IList<Friend> response;

            response = await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(response, Is.Null);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_SessionRevoked_DoesNotLogTransportErrorAsync()
        {
            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            int errors = _logger.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(ILoggerService.Error));

            Assert.That(errors, Is.Zero);
        }
        [Test]
        public async Task GetFriendsListByUserIdAsync_TypedRejection_InvalidatesSessionAsync()
        {
            var rejection = new FriendsFault
            {
                IsSuccess = false,
                FailureReason = FriendsReason.AccountSessionRequired
            };
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(
                Task.FromException<FriendContract[]>(new FaultException<FriendsFault>(rejection)));

            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(UserSession.Current.IsAccountSessionInvalidated, Is.True);
        }

        [TestCase("AnotherFailure")]
        [TestCase("AccountSessionRequired extra")]
        public async Task GetFriendsListByUserIdAsync_UnrelatedFault_KeepsSessionAsync(string reason)
        {
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(
                Task.FromException<FriendContract[]>(new FaultException(reason)));

            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(UserSession.Current.IsAccountSessionInvalidated, Is.False);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_Timeout_KeepsSessionAsync()
        {
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(
                Task.FromException<FriendContract[]>(new TimeoutException()));

            await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(UserSession.Current.IsAccountSessionInvalidated, Is.False);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_LateRejection_KeepsNewSessionAsync()
        {
            var pending = new TaskCompletionSource<FriendContract[]>();
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(pending.Task);
            Task<IList<Friend>> response = _client.GetFriendsListByUserIdAsync(AccountUserId);
            SetNewSession();

            pending.SetException(new FaultException("AccountSessionRequired"));
            await response;

            Assert.That(UserSession.Current.IsAccountSessionInvalidated, Is.False);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_LateSuccess_DiscardsOldDataAsync()
        {
            var pending = new TaskCompletionSource<FriendContract[]>();
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(pending.Task);
            Task<IList<Friend>> response = _client.GetFriendsListByUserIdAsync(AccountUserId);
            SetNewSession();

            pending.SetResult(new[]
            {
                new FriendContract
                {
                    UserId = 202,
                    Username = "old-session"
                }
            });
            IList<Friend> friends = await response;

            Assert.That(friends, Is.Null);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_ConcurrentRejections_NotifiesOnceAsync()
        {
            var first = new TaskCompletionSource<FriendContract[]>();
            var second = new TaskCompletionSource<FriendContract[]>();
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(first.Task, second.Task);
            int notifications = 0;
            EventHandler<AccountSessionInvalidatedEventArgs> handler = (_, __) =>
                Interlocked.Increment(ref notifications);
            UserSession.Current.AccountSessionInvalidated += handler;
            try
            {
                Task<IList<Friend>> firstResponse = _client.GetFriendsListByUserIdAsync(AccountUserId);
                Task<IList<Friend>> secondResponse = _client.GetFriendsListByUserIdAsync(AccountUserId);

                await Task.WhenAll(
                    Task.Run(() => first.SetException(new FaultException("AccountSessionRequired"))),
                    Task.Run(() => second.SetException(new FaultException("AccountSessionRequired"))));
                await Task.WhenAll(firstResponse, secondResponse);

                Assert.That(notifications, Is.EqualTo(1));
            }
            finally
            {
                UserSession.Current.AccountSessionInvalidated -= handler;
            }
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_NewLogin_ResumesQueriesAsync()
        {
            await _client.GetFriendsListByUserIdAsync(AccountUserId);
            SetNewSession();
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(Array.Empty<FriendContract>());

            IList<Friend> friends = await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(friends, Is.Empty);
        }

        [Test]
        public void BeforeSendRequest_NewLoginDuringOldRequest_PreservesOriginalHeader()
        {
            using (var scope = new AccountSessionRequestScope(UserSession.Current))
            using (Message request = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, "fixture-action"))
            {
                SetNewSession();
                var behavior = new AccountSessionEndpointBehavior();
                Message outgoing = request;

                behavior.BeforeSendRequest(ref outgoing, null);

                Assert.That(outgoing.Headers.GetHeader<string>("AccountSessionToken",
                    "urn:misiones-bazas:account-session"), Is.EqualTo("fixture-account-session"));
            }
        }

        [Test]
        public void GetFriendsListByUserIdAsync_StorageFault_ThrowsLocalStorageFailure()
        {
            ConfigureStorageFailure();

            Assert.That(async () => await _client.GetFriendsListByUserIdAsync(AccountUserId),
                Throws.TypeOf<SocialQueryUnavailableException>());
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_StorageFault_KeepsSessionAsync()
        {
            ConfigureStorageFailure();

            await ObserveStorageFailureAsync();

            Assert.That(UserSession.Current.IsAccountSessionInvalidated, Is.False);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_StorageFault_DoesNotReportConnectionFailureAsync()
        {
            ConfigureStorageFailure();
            int errors = 0;
            _client.ConnectionErrorOccurred += (_, __) => errors++;

            await ObserveStorageFailureAsync();

            Assert.That(errors, Is.Zero);
        }

        [Test]
        public async Task GetFriendsListByUserIdAsync_StorageRecovered_QueriesAgainAsync()
        {
            ConfigureStorageFailure();
            await ObserveStorageFailureAsync();
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(Array.Empty<FriendContract>());

            IList<Friend> friends = await _client.GetFriendsListByUserIdAsync(AccountUserId);

            Assert.That(friends, Is.Empty);
        }

        private async Task ObserveStorageFailureAsync()
        {
            try
            {
                await _client.GetFriendsListByUserIdAsync(AccountUserId);
            }
            catch (SocialQueryUnavailableException)
            {
                // The dedicated regression verifies the exception; these cases verify the surviving session.
            }
        }

        private void ConfigureStorageFailure()
        {
            var failure = new FriendsFault
            {
                IsSuccess = false,
                FailureReason = FriendsReason.PersistenceFailure
            };
            _connection.GetFriendsListByUserIdAsync(AccountUserId).Returns(
                Task.FromException<FriendContract[]>(new FaultException<FriendsFault>(failure)));
        }

        private static void SetNewSession()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = AccountUserId,
                AccountSessionToken = "fixture-new-session"
            });
        }
    }
}
