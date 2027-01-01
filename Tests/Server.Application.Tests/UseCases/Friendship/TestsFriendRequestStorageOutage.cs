using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Models;
using Application.Models.Friendship;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.UseCases.Friendship
{
    [TestFixture]
    public sealed class TestsFriendRequestStorageOutage
    {
        private const int SenderUserId = 1;
        private const int ReceiverUserId = 2;
        private const int ThirdUserId = 3;
        private const byte PendingFriendshipStatus = 1;
        private const string ThirdUsername = "Bri";

        private IFriendshipRepository _repository;
        private FriendshipUseCase _friendshipUseCase;
        private bool _isStorageAvailable;

        [SetUp]
        public void SetUp()
        {
            _isStorageAvailable = true;
            _repository = Substitute.For<IFriendshipRepository>();
            _repository.GetPendingFriendRequestsByUserIdAsync(Arg.Any<int>())
                .Returns(call => ReadRequestsAsync(SenderUserId, call.Arg<int>()));
            _repository.GetSentFriendRequestsByUserIdAsync(Arg.Any<int>())
                .Returns(call => ReadRequestsAsync(call.Arg<int>(), ReceiverUserId));
            _repository.GetFriendshipAsync(ReceiverUserId, SenderUserId).Returns(new FriendshipRecordData
            {
                IdUserLow = SenderUserId,
                IdUserHigh = ReceiverUserId,
                IsRequestedByLow = true,
                Status = PendingFriendshipStatus
            });
            _repository.GetFriendshipAsync(SenderUserId, ThirdUserId).Returns((FriendshipRecordData)null);
            IUserRepository userRepository = Substitute.For<IUserRepository>();
            userRepository.GetUserByUsername(ThirdUsername).Returns(new UserAccount { IdUser = ThirdUserId });
            _friendshipUseCase = new FriendshipUseCase(new FriendshipDependencyContext
            {
                FriendshipRepository = _repository,
                UserRepository = userRepository,
                LastKnownAccountData = new LastKnownAccountDataRegistry()
            }, Substitute.For<ILoggerService>());
        }

        [Test]
        public async Task GetPendingFriendRequestsByUserIdAsync_StorageFailsAfterBothReads_ReturnsReceivedAsync()
        {
            await ReadBothListsAsync(ReceiverUserId);
            _isStorageAvailable = false;

            List<FriendRequestData> requests =
                await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId);

            Assert.That(requests.Single().SenderIdUser, Is.EqualTo(SenderUserId));
        }

        [Test]
        public async Task GetSentFriendRequestsByUserIdAsync_StorageFailsAfterBothReads_ReturnsSentAsync()
        {
            await ReadBothListsAsync(SenderUserId);
            _isStorageAvailable = false;

            List<FriendRequestData> requests =
                await _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(SenderUserId);

            Assert.That(requests.Single().ReceiverIdUser, Is.EqualTo(ReceiverUserId));
        }

        [Test]
        public async Task GetPendingFriendRequestsByUserIdAsync_StorageFailsForAnotherAccount_PropagatesFailureAsync()
        {
            await ReadBothListsAsync(ReceiverUserId);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CapturePendingFailureAsync(ThirdUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task GetPendingFriendRequestsByUserIdAsync_CallerChangesReturnedList_PreservesLastKnownAsync()
        {
            (await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId)).Clear();
            _isStorageAvailable = false;

            List<FriendRequestData> requests =
                await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId);

            Assert.That(requests, Is.Not.Empty);
        }

        [Test]
        public async Task AcceptFriendRequestAsync_StorageFailsAfterwards_ForgetsReceivedRequestsAsync()
        {
            await ReadBothListsAsync(ReceiverUserId);
            await _friendshipUseCase.AcceptFriendRequestAsync(ReceiverUserId, SenderUserId);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CapturePendingFailureAsync(ReceiverUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task RejectFriendRequestAsync_StorageFailsAfterwards_ForgetsReceivedRequestsAsync()
        {
            await ReadBothListsAsync(ReceiverUserId);
            await _friendshipUseCase.RejectFriendRequestAsync(ReceiverUserId, SenderUserId);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CapturePendingFailureAsync(ReceiverUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task CancelFriendRequestAsync_StorageFailsAfterwards_ForgetsSentRequestsAsync()
        {
            await ReadBothListsAsync(SenderUserId);
            await _friendshipUseCase.CancelFriendRequestAsync(SenderUserId, ReceiverUserId);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CaptureSentFailureAsync(SenderUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task SendFriendRequestAsync_StorageFailsAfterwards_ForgetsSentRequestsAsync()
        {
            await ReadBothListsAsync(SenderUserId);
            await _friendshipUseCase.SendFriendRequestAsync(SenderUserId, ThirdUsername);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CaptureSentFailureAsync(SenderUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task SendFriendRequestAsync_StorageFailsAfterwards_ForgetsReceiverRequestsAsync()
        {
            await ReadBothListsAsync(ThirdUserId);
            await _friendshipUseCase.SendFriendRequestAsync(SenderUserId, ThirdUsername);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CapturePendingFailureAsync(ThirdUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task BlockPlayer_StorageFailsAfterwards_ForgetsReceivedRequestsAsync()
        {
            await ReadBothListsAsync(ReceiverUserId);
            _friendshipUseCase.BlockPlayer(ReceiverUserId, SenderUserId);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CapturePendingFailureAsync(ReceiverUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task GetPendingFriendRequestsByUserIdAsync_RequestAcceptedDuringRead_DoesNotKeepItAsync()
        {
            _repository.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId).Returns(_ => ReadDuringAcceptanceAsync());
            await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId);
            _isStorageAvailable = false;

            InvalidOperationException failure = await CapturePendingFailureAsync(ReceiverUserId);

            Assert.That(failure, Is.Not.Null);
        }

        private async Task ReadBothListsAsync(int userId)
        {
            await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(userId);
            await _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(userId);
        }

        private Task<InvalidOperationException> CapturePendingFailureAsync(int userId)
        {
            return ExceptionCapture.CaptureAsync<InvalidOperationException>(()
                => _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(userId));
        }

        private Task<InvalidOperationException> CaptureSentFailureAsync(int userId)
        {
            return ExceptionCapture.CaptureAsync<InvalidOperationException>(()
                => _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(userId));
        }

        private async Task<List<FriendRequestData>> ReadDuringAcceptanceAsync()
        {
            List<FriendRequestData> requests = await ReadRequestsAsync(SenderUserId, ReceiverUserId);
            await _friendshipUseCase.AcceptFriendRequestAsync(ReceiverUserId, SenderUserId);
            return requests;
        }

        private Task<List<FriendRequestData>> ReadRequestsAsync(int senderUserId, int receiverUserId)
        {
            if (!_isStorageAvailable)
            {
                throw new InvalidOperationException();
            }

            return Task.FromResult(new List<FriendRequestData>
            {
                new FriendRequestData { SenderIdUser = senderUserId, ReceiverIdUser = receiverUserId }
            });
        }
    }
}
