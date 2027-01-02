using System;
using System.Collections.Generic;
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
    public sealed class TestsFriendshipUseCase
    {
        private const int ZeroUserId = 0;
        private const int NegativeUserId = -1;
        private const int SenderUserId = 1;
        private const int ReceiverUserId = 2;
        private const int ThirdUserId = 3;
        private const int ExpectedSingleFriendCount = 1;

        private const byte PendingFriendshipStatus = 1;
        private const byte AcceptedFriendshipStatus = 2;

        private const string EmptyText = "";
        private const string WhitespaceText = "   ";
        private const string TargetUsername = "Bri";
        private const string PaddedTargetUsername = "  Bri  ";
        private const string NonExistingTargetUsername = "NonExistingUser";

        private IFriendshipRepository _friendshipRepository;
        private IUserRepository _userRepository;
        private ILoggerService _loggerService;
        private FriendshipUseCase _friendshipUseCase;
        private bool _isStorageAvailable;

        [SetUp]
        public void SetUp()
        {
            _friendshipRepository = Substitute.For<IFriendshipRepository>();
            _userRepository = Substitute.For<IUserRepository>();
            _loggerService = Substitute.For<ILoggerService>();
            _friendshipUseCase = new FriendshipUseCase(new FriendshipDependencyContext
            {
                FriendshipRepository = _friendshipRepository,
                UserRepository = _userRepository,
                LastKnownAccountData = new LastKnownAccountDataRegistry()
            }, _loggerService);
        }

        [TestCase(ZeroUserId, ReceiverUserId)]
        [TestCase(NegativeUserId, ReceiverUserId)]
        [TestCase(SenderUserId, ZeroUserId)]
        [TestCase(SenderUserId, SenderUserId)]
        public void CanSendGameInvitation_InvalidOrSameUserIds_ReturnsFalse(int senderId, int receiverId)
        {
            int evaluatedSenderId = senderId;

            bool canSend = _friendshipUseCase.CanSendGameInvitation(evaluatedSenderId, receiverId);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void CanSendGameInvitation_SenderBlockedReceiver_ReturnsFalse()
        {
            _friendshipRepository.IsPlayerBlockedByPlayerA(SenderUserId, ReceiverUserId).Returns(true);

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void CanSendGameInvitation_ReceiverBlockedSender_ReturnsFalse()
        {
            _friendshipRepository.IsPlayerBlockedByPlayerA(ReceiverUserId, SenderUserId).Returns(true);

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void CanSendGameInvitation_UnblockedExistingFriend_ReturnsTrue()
        {
            _friendshipRepository.GetFriendsListByUserId(SenderUserId).Returns(new List<FriendSummaryData>
            {
                new FriendSummaryData
                {
                    IdUser = ReceiverUserId,
                    Username = TargetUsername
                }
            });

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.True);
        }

        [Test]
        public void CanSendGameInvitation_UnblockedNonFriend_ReturnsFalse()
        {
            _friendshipRepository.GetFriendsListByUserId(SenderUserId).Returns(new List<FriendSummaryData>
            {
                new FriendSummaryData
                {
                    IdUser = ThirdUserId,
                    Username = TargetUsername
                }
            });

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void CanSendGameInvitation_RepositoryThrowsInvalidOperation_ReturnsFalse()
        {
            _friendshipRepository.When(repository => repository.GetFriendsListByUserId(SenderUserId))
                .Throw<InvalidOperationException>();

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public void CanSendGameInvitation_StorageFailsWithLastKnownFriend_ReturnsTrue()
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId);
            ConfigureBlockQueryOutage();
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _isStorageAvailable = false;

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.True);
        }

        [Test]
        public void CanSendGameInvitation_StorageFailsWithoutFriendship_ReturnsFalse()
        {
            ConfigureStoredFriends(SenderUserId, ThirdUserId);
            ConfigureBlockQueryOutage();
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _isStorageAvailable = false;

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.False);
        }

        [TestCase(SenderUserId, ReceiverUserId)]
        [TestCase(ReceiverUserId, SenderUserId)]
        public void CanSendGameInvitation_StorageFailsAfterBlock_ReturnsFalse(int blockerUserId, int targetUserId)
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId);
            ConfigureBlockQueryOutage();
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _friendshipUseCase.BlockPlayer(blockerUserId, targetUserId);
            _isStorageAvailable = false;

            bool canSend = _friendshipUseCase.CanSendGameInvitation(SenderUserId, ReceiverUserId);

            Assert.That(canSend, Is.False);
        }

        [Test]
        public async Task SendFriendRequestAsync_ValidParameters_ReturnsSuccessAsync()
        {
            ConfigureTargetAccount(ReceiverUserId, TargetUsername);

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(SenderUserId,
                PaddedTargetUsername);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public async Task SendFriendRequestAsync_ValidParameters_CreatesFriendRequestInRepositoryAsync()
        {
            bool hasCreatedRequest = false;
            ConfigureTargetAccount(ReceiverUserId, TargetUsername);
            _friendshipRepository.When(repository => repository.CreateFriendRequestAsync(SenderUserId, ReceiverUserId))
                .Do(_ => hasCreatedRequest = true);

            await _friendshipUseCase.SendFriendRequestAsync(SenderUserId, TargetUsername);

            Assert.That(hasCreatedRequest, Is.True);
        }

        [TestCase(NegativeUserId, TargetUsername)]
        [TestCase(ZeroUserId, TargetUsername)]
        [TestCase(SenderUserId, null)]
        [TestCase(SenderUserId, EmptyText)]
        [TestCase(SenderUserId, WhitespaceText)]
        public async Task SendFriendRequestAsync_InvalidParameters_ReturnsValidationErrorCodeAsync(int senderId,
            string targetUsername)
        {
            int evaluatedSenderId = senderId;

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(evaluatedSenderId,
                targetUsername);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public async Task SendFriendRequestAsync_NonExistentTargetUsername_ReturnsUserNotFoundErrorCodeAsync()
        {
            _userRepository.GetUserByUsername(NonExistingTargetUsername).Returns((UserAccount)null);

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(SenderUserId,
                NonExistingTargetUsername);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.UserNotFound));
        }

        [Test]
        public async Task SendFriendRequestAsync_SelfTargetUsername_ReturnsValidationErrorCodeAsync()
        {
            ConfigureTargetAccount(SenderUserId, TargetUsername);

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(SenderUserId,
                TargetUsername);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public async Task SendFriendRequestAsync_BlockedTargetPlayer_ReturnsPlayerBlockedErrorCodeAsync()
        {
            ConfigureTargetAccount(ReceiverUserId, TargetUsername);
            _friendshipRepository.IsPlayerBlockedByPlayerA(ReceiverUserId, SenderUserId).Returns(true);

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(SenderUserId,
                TargetUsername);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PlayerBlocked));
        }

        [Test]
        public async Task SendFriendRequestAsync_ExistingFriendshipRecord_ReturnsDuplicateErrorCodeAsync()
        {
            ConfigureTargetAccount(ReceiverUserId, TargetUsername);
            _friendshipRepository.GetFriendshipAsync(SenderUserId, ReceiverUserId)
                .Returns(CreateRecord(true, PendingFriendshipStatus));

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(SenderUserId,
                TargetUsername);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.Duplicate));
        }

        [Test]
        public async Task SendFriendRequestAsync_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureAsync()
        {
            _userRepository.When(repository => repository.GetUserByUsername(TargetUsername))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = await _friendshipUseCase.SendFriendRequestAsync(SenderUserId,
                TargetUsername);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public async Task AcceptFriendRequestAsync_PendingRequestFromLowUser_ReturnsSuccessAsync()
        {
            _friendshipRepository.GetFriendshipAsync(ReceiverUserId, SenderUserId)
                .Returns(CreateRecord(true, PendingFriendshipStatus));

            FriendshipActionOutcome outcome = await _friendshipUseCase.AcceptFriendRequestAsync(ReceiverUserId,
                SenderUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public async Task AcceptFriendRequestAsync_PendingRequestFromHighUser_UpdatesStatusToAcceptedAsync()
        {
            byte updatedStatus = ZeroUserId;
            _friendshipRepository.GetFriendshipAsync(SenderUserId, ReceiverUserId)
                .Returns(CreateRecord(false, PendingFriendshipStatus));
            _friendshipRepository.When(repository => repository.UpdateFriendshipStatusAsync(SenderUserId,
                ReceiverUserId, Arg.Any<byte>())).Do(callInfo => updatedStatus = callInfo.Arg<byte>());

            await _friendshipUseCase.AcceptFriendRequestAsync(SenderUserId, ReceiverUserId);

            Assert.That(updatedStatus, Is.EqualTo(AcceptedFriendshipStatus));
        }

        [TestCase(ZeroUserId, SenderUserId)]
        [TestCase(ReceiverUserId, ZeroUserId)]
        [TestCase(SenderUserId, SenderUserId)]
        public async Task AcceptFriendRequestAsync_InvalidUserIds_ReturnsValidationErrorCodeAsync(int receiverId,
            int senderId)
        {
            int evaluatedReceiverId = receiverId;

            FriendshipActionOutcome outcome = await _friendshipUseCase.AcceptFriendRequestAsync(evaluatedReceiverId,
                senderId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public async Task AcceptFriendRequestAsync_SenderAttemptsToAcceptOwnRequest_ReturnsInvalidStateErrorCodeAsync()
        {
            _friendshipRepository.GetFriendshipAsync(SenderUserId, ReceiverUserId)
                .Returns(CreateRecord(true, PendingFriendshipStatus));

            FriendshipActionOutcome outcome = await _friendshipUseCase.AcceptFriendRequestAsync(SenderUserId,
                ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.InvalidState));
        }

        [Test]
        public async Task AcceptFriendRequestAsync_AlreadyAcceptedRecord_ReturnsInvalidStateErrorCodeAsync()
        {
            _friendshipRepository.GetFriendshipAsync(ReceiverUserId, SenderUserId)
                .Returns(CreateRecord(true, AcceptedFriendshipStatus));

            FriendshipActionOutcome outcome = await _friendshipUseCase.AcceptFriendRequestAsync(ReceiverUserId,
                SenderUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.InvalidState));
        }

        [Test]
        public async Task AcceptFriendRequestAsync_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureAsync()
        {
            _friendshipRepository.When(repository => repository.GetFriendshipAsync(ReceiverUserId, SenderUserId))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = await _friendshipUseCase.AcceptFriendRequestAsync(ReceiverUserId,
                SenderUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public async Task RejectFriendRequestAsync_PendingRequestForReceiver_ReturnsSuccessAsync()
        {
            _friendshipRepository.GetFriendshipAsync(ReceiverUserId, SenderUserId)
                .Returns(CreateRecord(true, PendingFriendshipStatus));

            FriendshipActionOutcome outcome = await _friendshipUseCase.RejectFriendRequestAsync(ReceiverUserId,
                SenderUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public async Task RejectFriendRequestAsync_MissingRequest_ReturnsInvalidStateErrorCodeAsync()
        {
            _friendshipRepository.GetFriendshipAsync(ReceiverUserId, SenderUserId).Returns((FriendshipRecordData)null);

            FriendshipActionOutcome outcome = await _friendshipUseCase.RejectFriendRequestAsync(ReceiverUserId,
                SenderUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.InvalidState));
        }

        [Test]
        public async Task RejectFriendRequestAsync_SameUserIds_ReturnsValidationErrorCodeAsync()
        {
            int userId = SenderUserId;

            FriendshipActionOutcome outcome = await _friendshipUseCase.RejectFriendRequestAsync(userId, userId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public async Task RejectFriendRequestAsync_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureAsync()
        {
            _friendshipRepository.When(repository => repository.GetFriendshipAsync(ReceiverUserId, SenderUserId))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = await _friendshipUseCase.RejectFriendRequestAsync(ReceiverUserId,
                SenderUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public async Task CancelFriendRequestAsync_PendingRequestSentBySender_DeletesFriendshipRecordAsync()
        {
            bool hasDeletedRequest = false;
            _friendshipRepository.GetFriendshipAsync(ReceiverUserId, SenderUserId)
                .Returns(CreateRecord(true, PendingFriendshipStatus));
            _friendshipRepository.When(repository => repository.DeleteFriendshipAsync(ReceiverUserId, SenderUserId))
                .Do(_ => hasDeletedRequest = true);

            await _friendshipUseCase.CancelFriendRequestAsync(SenderUserId, ReceiverUserId);

            Assert.That(hasDeletedRequest, Is.True);
        }

        [Test]
        public async Task CancelFriendRequestAsync_NoMatchingPendingRequest_ReturnsInvalidStateErrorCodeAsync()
        {
            _friendshipRepository.GetFriendshipAsync(ReceiverUserId, SenderUserId).Returns((FriendshipRecordData)null);

            FriendshipActionOutcome outcome = await _friendshipUseCase.CancelFriendRequestAsync(SenderUserId,
                ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.InvalidState));
        }

        [Test]
        public async Task CancelFriendRequestAsync_InvalidSenderId_ReturnsValidationErrorCodeAsync()
        {
            int invalidSenderId = ZeroUserId;

            FriendshipActionOutcome outcome = await _friendshipUseCase.CancelFriendRequestAsync(invalidSenderId,
                ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public async Task CancelFriendRequestAsync_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureAsync()
        {
            _friendshipRepository.When(repository => repository.GetFriendshipAsync(ReceiverUserId, SenderUserId))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = await _friendshipUseCase.CancelFriendRequestAsync(SenderUserId,
                ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public void RemoveFriend_ValidDistinctUserIds_ReturnsSuccessErrorCode()
        {
            int userId = SenderUserId;

            FriendshipActionOutcome outcome = _friendshipUseCase.RemoveFriend(userId, ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.None));
        }

        [Test]
        public void RemoveFriend_SameUserIds_ReturnsValidationErrorCode()
        {
            int userId = SenderUserId;

            FriendshipActionOutcome outcome = _friendshipUseCase.RemoveFriend(userId, userId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public void RemoveFriend_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureErrorCode()
        {
            _friendshipRepository.When(repository => repository.RemoveFriendship(SenderUserId, ReceiverUserId))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = _friendshipUseCase.RemoveFriend(SenderUserId, ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public void BlockPlayer_ValidDistinctUserIds_ReturnsSuccess()
        {
            int blockerId = SenderUserId;

            FriendshipActionOutcome outcome = _friendshipUseCase.BlockPlayer(blockerId, ReceiverUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void BlockPlayer_SameUserIds_ReturnsValidationErrorCode()
        {
            int blockerId = SenderUserId;

            FriendshipActionOutcome outcome = _friendshipUseCase.BlockPlayer(blockerId, blockerId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public void BlockPlayer_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureErrorCode()
        {
            _friendshipRepository.When(repository => repository.BlockPlayer(SenderUserId, ReceiverUserId))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = _friendshipUseCase.BlockPlayer(SenderUserId, ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public void UnblockPlayer_ValidDistinctUserIds_ReturnsSuccess()
        {
            int blockerId = SenderUserId;

            FriendshipActionOutcome outcome = _friendshipUseCase.UnblockPlayer(blockerId, ReceiverUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void UnblockPlayer_InvalidUserId_ReturnsValidationErrorCode()
        {
            int invalidBlockerId = NegativeUserId;

            FriendshipActionOutcome outcome = _friendshipUseCase.UnblockPlayer(invalidBlockerId, ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.ValidationFailed));
        }

        [Test]
        public void UnblockPlayer_RepositoryThrowsInvalidOperation_ReturnsPersistenceFailureErrorCode()
        {
            _friendshipRepository.When(repository => repository.UnblockPlayer(SenderUserId, ReceiverUserId))
                .Throw<InvalidOperationException>();

            FriendshipActionOutcome outcome = _friendshipUseCase.UnblockPlayer(SenderUserId, ReceiverUserId);

            Assert.That(outcome.FailureReason, Is.EqualTo(FriendshipFailureReason.PersistenceFailure));
        }

        [Test]
        public void GetFriendsListByUserId_ValidUserId_ReturnsRepositoryFriendsList()
        {
            List<FriendSummaryData> expectedFriends = new List<FriendSummaryData>
            {
                new FriendSummaryData { IdUser = ReceiverUserId, Username = TargetUsername }
            };
            _friendshipRepository.GetFriendsListByUserId(SenderUserId).Returns(expectedFriends);

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(SenderUserId);

            Assert.That(friends, Is.SameAs(expectedFriends));
        }

        [Test]
        public void GetFriendsListByUserId_InvalidUserId_ReturnsEmptyList()
        {
            int invalidUserId = ZeroUserId;

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(invalidUserId);

            Assert.That(friends, Is.Empty);
        }

        [Test]
        public void GetFriendsListByUserId_RepositoryThrowsInvalidOperation_ThrowsStorageFailure()
        {
            _friendshipRepository.When(repository => repository.GetFriendsListByUserId(SenderUserId))
                .Throw<InvalidOperationException>();

            Assert.That(() => _friendshipUseCase.GetFriendsListByUserId(SenderUserId),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GetFriendsListByUserId_StorageFailsAfterSuccessfulRead_ReturnsLastKnownFriends()
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId, ThirdUserId);
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _isStorageAvailable = false;

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(SenderUserId);

            Assert.That(friends.ConvertAll(friend => friend.IdUser),
                Is.EqualTo(new[] { ReceiverUserId, ThirdUserId }));
        }

        [Test]
        public void GetFriendsListByUserId_StorageFailsForAnotherAccount_ThrowsStorageFailure()
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId);
            ConfigureStoredFriends(ThirdUserId, ReceiverUserId);
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _isStorageAvailable = false;

            Assert.That(() => _friendshipUseCase.GetFriendsListByUserId(ThirdUserId),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GetFriendsListByUserId_CallerChangesReturnedList_PreservesLastKnownFriends()
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId);
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId).Clear();
            _isStorageAvailable = false;

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(SenderUserId);

            Assert.That(friends, Has.Count.EqualTo(ExpectedSingleFriendCount));
        }

        [TestCase(SenderUserId, ReceiverUserId)]
        [TestCase(ReceiverUserId, SenderUserId)]
        public void RemoveFriend_StorageFailsAfterwards_ExcludesRemovedFriend(int requesterUserId, int friendUserId)
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId, ThirdUserId);
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _friendshipUseCase.RemoveFriend(requesterUserId, friendUserId);
            _isStorageAvailable = false;

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(SenderUserId);

            Assert.That(friends.ConvertAll(friend => friend.IdUser), Is.EqualTo(new[] { ThirdUserId }));
        }

        [TestCase(SenderUserId, ReceiverUserId)]
        [TestCase(ReceiverUserId, SenderUserId)]
        public void BlockPlayer_StorageFailsAfterwards_ExcludesBlockedFriend(int blockerUserId, int targetUserId)
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId, ThirdUserId);
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _friendshipUseCase.BlockPlayer(blockerUserId, targetUserId);
            _isStorageAvailable = false;

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(SenderUserId);

            Assert.That(friends.ConvertAll(friend => friend.IdUser), Is.EqualTo(new[] { ThirdUserId }));
        }

        [Test]
        public void RemoveFriend_StorageFails_PreservesLastKnownFriend()
        {
            ConfigureStoredFriends(SenderUserId, ReceiverUserId);
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _isStorageAvailable = false;
            _friendshipRepository.When(repository => repository.RemoveFriendship(SenderUserId, ReceiverUserId))
                .Throw<InvalidOperationException>();
            _friendshipUseCase.RemoveFriend(SenderUserId, ReceiverUserId);

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(SenderUserId);

            Assert.That(friends, Has.Count.EqualTo(ExpectedSingleFriendCount));
        }

        [Test]
        public void GetFriendsListByUserId_RemovalInvalidatesFirstRead_ThrowsStorageFailure()
        {
            _isStorageAvailable = true;
            _friendshipRepository.GetFriendsListByUserId(SenderUserId).Returns(_ => ReadFriendsDuringRemoval());
            _friendshipUseCase.GetFriendsListByUserId(SenderUserId);
            _isStorageAvailable = false;

            Assert.That(() => _friendshipUseCase.GetFriendsListByUserId(SenderUserId),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GetPendingFriendRequestsByUserIdAsync_ValidUserId_ReturnsRepositoryRequestsAsync()
        {
            List<FriendRequestData> expectedRequests = new List<FriendRequestData>
            {
                new FriendRequestData { SenderIdUser = SenderUserId, ReceiverIdUser = ReceiverUserId }
            };
            _friendshipRepository.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId).Returns(expectedRequests);

            List<FriendRequestData> requests = await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(
                ReceiverUserId);

            Assert.That(requests, Is.SameAs(expectedRequests));
        }

        [Test]
        public async Task GetPendingFriendRequestsByUserIdAsync_StorageFailsBeforeAnyRead_PropagatesFailureAsync()
        {
            _friendshipRepository.When(repository => repository.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId))
                .Throw<InvalidOperationException>();

            InvalidOperationException failure = await ExceptionCapture.CaptureAsync<InvalidOperationException>(()
                => _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(ReceiverUserId));

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public async Task GetSentFriendRequestsByUserIdAsync_ValidUserId_ReturnsRepositoryRequestsAsync()
        {
            List<FriendRequestData> expectedRequests = new List<FriendRequestData>
            {
                new FriendRequestData { SenderIdUser = SenderUserId, ReceiverIdUser = ReceiverUserId }
            };
            _friendshipRepository.GetSentFriendRequestsByUserIdAsync(SenderUserId).Returns(expectedRequests);

            List<FriendRequestData> requests = await _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(
                SenderUserId);

            Assert.That(requests, Is.SameAs(expectedRequests));
        }

        [Test]
        public async Task GetSentFriendRequestsByUserIdAsync_StorageFailsBeforeAnyRead_PropagatesFailureAsync()
        {
            _friendshipRepository.When(repository => repository.GetSentFriendRequestsByUserIdAsync(SenderUserId))
                .Throw<InvalidOperationException>();

            InvalidOperationException failure = await ExceptionCapture.CaptureAsync<InvalidOperationException>(()
                => _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(SenderUserId));

            Assert.That(failure, Is.Not.Null);
        }

        private void ConfigureTargetAccount(int userId, string username)
        {
            _userRepository.GetUserByUsername(username).Returns(new UserAccount
            {
                IdUser = userId,
                Username = username
            });
        }

        private static FriendshipRecordData CreateRecord(bool isRequestedByLow, byte status)
        {
            return new FriendshipRecordData
            {
                IdUserLow = SenderUserId,
                IdUserHigh = ReceiverUserId,
                IsRequestedByLow = isRequestedByLow,
                Status = status
            };
        }

        private void ConfigureStoredFriends(int userId, params int[] friendUserIds)
        {
            _isStorageAvailable = true;
            _friendshipRepository.GetFriendsListByUserId(userId).Returns(_ => ReadStoredFriends(friendUserIds));
        }

        private List<FriendSummaryData> ReadStoredFriends(params int[] friendUserIds)
        {
            ThrowWhenStorageUnavailable();
            return new List<int>(friendUserIds).ConvertAll(
                friendUserId => new FriendSummaryData { IdUser = friendUserId });
        }

        private List<FriendSummaryData> ReadFriendsDuringRemoval()
        {
            List<FriendSummaryData> friends = ReadStoredFriends(ReceiverUserId);
            _friendshipUseCase.RemoveFriend(ReceiverUserId, SenderUserId);
            return friends;
        }

        private void ConfigureBlockQueryOutage()
        {
            _friendshipRepository.IsPlayerBlockedByPlayerA(Arg.Any<int>(), Arg.Any<int>())
                .Returns(_ => IsPlayerBlockedInStorage());
        }

        private bool IsPlayerBlockedInStorage()
        {
            ThrowWhenStorageUnavailable();
            return false;
        }

        private void ThrowWhenStorageUnavailable()
        {
            if (!_isStorageAvailable)
            {
                throw new InvalidOperationException();
            }
        }
    }
}
