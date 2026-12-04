using System;
using System.Threading.Tasks;
using Application.Models;
using Application.Models.Friendship;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.UseCases.Friendship
{
    [TestFixture]
    public sealed class TestsFriendshipUseCase
    {
        private IFriendshipRepository _friendshipRepository;
        private IUserRepository _userRepository;
        private ILoggerService _loggerService;
        private FriendshipUseCase _friendshipUseCase;

        [SetUp]
        public void SetUp()
        {
            _friendshipRepository = Substitute.For<IFriendshipRepository>();
            _userRepository = Substitute.For<IUserRepository>();
            _loggerService = Substitute.For<ILoggerService>();
            _friendshipUseCase = new FriendshipUseCase(_friendshipRepository, _userRepository, _loggerService);
        }

        [Test]
        public async Task SendFriendRequestAsync_ValidParameters_ReturnsSuccessAsync()
        {
            const int SenderUserId = 1;
            const int ReceiverUserId = 2;
            const string TargetUsername = "Bri";
            var targetAccount = new UserAccount
            {
                IdUser = ReceiverUserId,
                Username = TargetUsername
            };
            _userRepository.GetUserByUsername(TargetUsername).Returns(targetAccount);
            _friendshipRepository.IsPlayerBlockedByPlayerA(SenderUserId, targetAccount.IdUser).Returns(false);

            FriendshipActionOutcome friendshipActionOutcome = await _friendshipUseCase.SendFriendRequestAsync(
                SenderUserId, TargetUsername);

            Assert.That(friendshipActionOutcome.IsSuccess, Is.True);
        }

        [Test]
        public async Task SendFriendRequestAsync_NegativeSenderUserId_ReturnsValidationErrorCodeAsync()
        {
            const int InvalidUserId = -1;
            const int ValidationFailedErrorCode = 101;
            const string TargetUsername = "Bri";

            FriendshipActionOutcome friendshipActionOutcome = await _friendshipUseCase.SendFriendRequestAsync(
                InvalidUserId, TargetUsername);

            Assert.That(friendshipActionOutcome.ErrorCode, Is.EqualTo(ValidationFailedErrorCode));
        }

        [Test]
        public async Task SendFriendRequestAsync_NonExistentTargetUsername_ReturnsUserNotFoundErrorCodeAsync()
        {
            const int SenderUserId = 1;
            const int UserNotFoundErrorCode = 102;
            const string NonExistingTargetUsername = "NonExistingUser";
            _userRepository.GetUserByUsername(NonExistingTargetUsername).Returns((UserAccount)null);

            FriendshipActionOutcome friendshipActionOutcome = await _friendshipUseCase.SendFriendRequestAsync(
                SenderUserId, NonExistingTargetUsername);

            Assert.That(friendshipActionOutcome.ErrorCode, Is.EqualTo(UserNotFoundErrorCode));
        }

        [Test]
        public void BlockPlayer_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureErrorCode()
        {
            const int BlockerUserId = 1;
            const int TargetUserId = 2;
            const int PersistenceFailureErrorCode = 201;
            _friendshipRepository.When(friendshipRepository => friendshipRepository.BlockPlayer(
                BlockerUserId, TargetUserId)).Throw<InvalidOperationException>();

            FriendshipActionOutcome friendshipActionOutcome = _friendshipUseCase.BlockPlayer(
                BlockerUserId, TargetUserId);

            Assert.That(friendshipActionOutcome.ErrorCode, Is.EqualTo(PersistenceFailureErrorCode));
        }
    }
}
