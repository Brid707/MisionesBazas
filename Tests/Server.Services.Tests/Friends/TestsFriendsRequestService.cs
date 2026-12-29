using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models.Friendship;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.DataContracts.Friendship;
using Services.Security;
using Services.Services;
using ContractData = Services.DataContracts;

namespace Server.Services.Tests.Friends
{
    [TestFixture]
    public sealed class TestsFriendsRequestService
    {
        private const int CallerUserId = 41;
        private const int OtherUserId = 42;
        private const int InvalidUserId = -1;
        private const int OversizedUsernameLength = 51;
        private const char UsernameCharacter = 'a';

        private IFriendshipUseCase _friendshipUseCase;
        private FriendsRequestService _service;

        [SetUp]
        public void SetUp()
        {
            _friendshipUseCase = Substitute.For<IFriendshipUseCase>();
            IFriendshipRequestAuthorizer authorizer = Substitute.For<IFriendshipRequestAuthorizer>();
            authorizer.IsRequestAllowed(CallerUserId).Returns(true);
            _service = new FriendsRequestService(_friendshipUseCase,
                Substitute.For<IFriendshipNotificationDispatcher>(), authorizer);
        }

        [Test]
        public async Task SendFriendRequestAsync_SessionOfAnotherAccount_ReturnsSessionRequiredAsync()
        {
            FriendshipOperationResult result = await _service.SendFriendRequestAsync(OtherUserId, "pilot");

            Assert.That(result.FailureReason,
                Is.EqualTo(ContractData.FriendshipFailureReason.AccountSessionRequired));
        }

        [Test]
        public async Task SendFriendRequestAsync_OversizedUsername_ReturnsValidationFailureAsync()
        {
            FriendshipOperationResult result = await _service.SendFriendRequestAsync(CallerUserId,
                new string(UsernameCharacter, OversizedUsernameLength));

            Assert.That(result.FailureReason,
                Is.EqualTo(ContractData.FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public async Task AcceptFriendRequestAsync_SessionOfSender_DoesNotReachUseCaseAsync()
        {
            await _service.AcceptFriendRequestAsync(OtherUserId, CallerUserId);

            await _friendshipUseCase.DidNotReceiveWithAnyArgs().AcceptFriendRequestAsync(default, default);
        }

        [Test]
        public async Task CancelFriendRequestAsync_InvalidReceiver_ReturnsValidationFailureAsync()
        {
            FriendshipOperationResult result = await _service.CancelFriendRequestAsync(CallerUserId, InvalidUserId);

            Assert.That(result.FailureReason,
                Is.EqualTo(ContractData.FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public void GetSentFriendRequestByUserIdAsync_SessionOfAnotherAccount_ThrowsFault()
        {
            Assert.That(async () => await _service.GetSentFriendRequestByUserIdAsync(OtherUserId),
                Throws.TypeOf<FaultException>());
        }

        [Test]
        public async Task GetPendingFriendRequestByUserIdAsync_OwnSession_ReturnsRequestsAsync()
        {
            _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(CallerUserId).Returns(
                new List<FriendRequestData> { new FriendRequestData { SenderIdUser = OtherUserId } });

            List<FriendRequest> requests = await _service.GetPendingFriendRequestByUserIdAsync(CallerUserId);

            Assert.That(requests[0].SenderUserId, Is.EqualTo(OtherUserId));
        }
    }
}
