using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Models;
using Application.Models.Friendship;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsAccountDeletionLastKnownData
    {
        private const int DeletedUserId = 7;
        private const int OtherUserId = 9;
        private const int LeaderboardSize = 20;
        private const string AccountSessionToken = "fixture-session";
        private const string StorageFailureMessage = "Simulated lost commit acknowledgement";
        private static readonly string PasswordHash = new string('A', 64);
        private static readonly Guid DeletedImageId = new Guid("8f6d2c51-3b7e-4a90-9c14-5e2d7a1b6f38");

        private IPlayerProfileRepository _profileRepository;
        private IAccountDeletionRepository _deletionRepository;
        private PlayerProfileUseCase _profileUseCase;
        private ProfileImageUseCase _imageUseCase;
        private CardSkinUseCase _cardSkinUseCase;
        private FriendshipUseCase _friendshipUseCase;
        private AccountDeletionUseCase _deletionUseCase;
        private bool _isStorageAvailable;

        [SetUp]
        public async Task SetUpAsync()
        {
            _isStorageAvailable = true;
            var lastKnownAccountData = new LastKnownAccountDataRegistry();
            _profileRepository = CreateProfileRepository();
            IExperienceRepository experienceRepository = Substitute.For<IExperienceRepository>();
            experienceRepository.GetPlayerLeaderboard(LeaderboardSize).Returns(_ => ReadLeaderboard());
            _profileUseCase = new PlayerProfileUseCase(_profileRepository, experienceRepository,
                lastKnownAccountData);
            _imageUseCase = new ProfileImageUseCase(new ProfileImageDependencyContext
            {
                PlayerProfileRepository = _profileRepository,
                LastKnownAccountData = lastKnownAccountData
            });
            _cardSkinUseCase = new CardSkinUseCase(new CardSkinDependencyContext
            {
                PlayerProfileRepository = _profileRepository,
                LastKnownAccountData = lastKnownAccountData
            });
            _friendshipUseCase = new FriendshipUseCase(new FriendshipDependencyContext
            {
                FriendshipRepository = CreateFriendshipRepository(),
                UserRepository = Substitute.For<IUserRepository>(),
                LastKnownAccountData = lastKnownAccountData
            }, Substitute.For<ILoggerService>());
            _deletionRepository = Substitute.For<IAccountDeletionRepository>();
            _deletionRepository.AnonymizeAccount(DeletedUserId, PasswordHash).Returns(
                AccountAnonymizationOutcome.CreateDeleted(DeletedImageId, new[] { OtherUserId }));
            _deletionUseCase = CreateDeletionUseCase(lastKnownAccountData);
            await ReadAllDataAsync();
        }

        [Test]
        public void DeleteOwnAccount_StorageFailsAfterwards_ForgetsOwnProfile()
        {
            DeleteAccountAndStopStorage();

            PlayerProfileUnavailableException failure = ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _profileUseCase.GetOwnProfile(DeletedUserId));

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void DeleteOwnAccount_CommitUnconfirmed_ForgetsOwnProfile()
        {
            _deletionRepository.AnonymizeAccount(DeletedUserId, PasswordHash).Returns(_ =>
                throw new AccountDeletionPersistenceException(StorageFailureMessage, null, true));
            DeleteAccountAndStopStorage();

            PlayerProfileUnavailableException failure = ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _profileUseCase.GetOwnProfile(DeletedUserId));

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void DeleteOwnAccount_InvalidPassword_KeepsOwnProfile()
        {
            _deletionRepository.AnonymizeAccount(DeletedUserId, PasswordHash).Returns(
                AccountAnonymizationOutcome.CreateRejected(AccountDeletionStatus.InvalidPassword));
            DeleteAccountAndStopStorage();

            OwnPlayerProfile profile = _profileUseCase.GetOwnProfile(DeletedUserId);

            Assert.That(profile, Is.Not.Null);
        }

        [Test]
        public void DeleteOwnAccount_StorageFailsAfterwards_ForgetsImageReference()
        {
            DeleteAccountAndStopStorage();

            PlayerProfileUnavailableException failure = ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _imageUseCase.GetPlayerProfileImages(new[] { DeletedUserId }));

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void DeleteOwnAccount_StorageFailsAfterwards_ForgetsCardSkin()
        {
            DeleteAccountAndStopStorage();

            EquippedCardSkinData[] equipped = _cardSkinUseCase.GetEquippedCardSkins(new[] { DeletedUserId });

            Assert.That(equipped.Single().CardSkin, Is.EqualTo(CardSkin.Default));
        }

        [Test]
        public void DeleteOwnAccount_StorageFailsAfterwards_LeavesLeaderboardWithoutAccount()
        {
            DeleteAccountAndStopStorage();

            IReadOnlyList<PlayerLevelRankingEntry> entries =
                _profileUseCase.GetExperienceLeaderboard(LeaderboardSize);

            Assert.That(entries.Select(entry => entry.IdUser), Is.EqualTo(new[] { OtherUserId }));
        }

        [Test]
        public void DeleteOwnAccount_StorageFailsAfterwards_LeavesFriendsOfOthersWithoutAccount()
        {
            DeleteAccountAndStopStorage();

            List<FriendSummaryData> friends = _friendshipUseCase.GetFriendsListByUserId(OtherUserId);

            Assert.That(friends, Is.Empty);
        }

        [Test]
        public async Task DeleteOwnAccount_StorageFailsAfterwards_LeavesReceivedByOthersWithoutAccountAsync()
        {
            DeleteAccountAndStopStorage();

            List<FriendRequestData> requests =
                await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(OtherUserId);

            Assert.That(requests, Is.Empty);
        }

        [Test]
        public async Task DeleteOwnAccount_StorageFailsAfterwards_LeavesSentByOthersWithoutAccountAsync()
        {
            DeleteAccountAndStopStorage();

            List<FriendRequestData> requests =
                await _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(OtherUserId);

            Assert.That(requests, Is.Empty);
        }

        private async Task ReadAllDataAsync()
        {
            _profileUseCase.GetOwnProfile(DeletedUserId);
            _profileUseCase.GetExperienceLeaderboard(LeaderboardSize);
            _imageUseCase.GetPlayerProfileImages(new[] { DeletedUserId });
            _cardSkinUseCase.GetEquippedCardSkins(new[] { DeletedUserId });
            _friendshipUseCase.GetFriendsListByUserId(OtherUserId);
            await _friendshipUseCase.GetPendingFriendRequestsByUserIdAsync(OtherUserId);
            await _friendshipUseCase.GetSentFriendRequestsByUserIdAsync(OtherUserId);
        }

        private void DeleteAccountAndStopStorage()
        {
            _deletionUseCase.DeleteOwnAccount(new AccountDeletionRequest
            {
                AccountSessionToken = AccountSessionToken,
                CurrentPasswordHash = PasswordHash
            });
            _isStorageAvailable = false;
        }

        private AccountDeletionUseCase CreateDeletionUseCase(LastKnownAccountDataRegistry lastKnownAccountData)
        {
            IAccountAccessPolicy accountAccess = Substitute.For<IAccountAccessPolicy>();
            accountAccess.ResolveUnbannedAccountUserId(AccountSessionToken).Returns(DeletedUserId);
            accountAccess.IsAccountOperationAllowed(DeletedUserId, AccountSessionToken).Returns(true);
            return new AccountDeletionUseCase(new AccountDeletionDependencyContext
            {
                AccountAccess = accountAccess,
                Challenges = new FakeAccountCredentialChallengeStore(),
                Repository = _deletionRepository,
                Participation = Substitute.For<IAccountParticipationGuard>(),
                Publisher = Substitute.For<IAccountDeletionPublisher>(),
                ProfileImages = Substitute.For<IProfileImageStorage>(),
                LastKnownAccountData = lastKnownAccountData
            }, Substitute.For<ILoggerService>());
        }

        private IPlayerProfileRepository CreateProfileRepository()
        {
            IPlayerProfileRepository repository = Substitute.For<IPlayerProfileRepository>();
            repository.GetOwnProfile(DeletedUserId).Returns(_ => ReadOwnProfile());
            repository.GetProfileImages(Arg.Any<int[]>()).Returns(_ => ReadImageReferences());
            repository.GetEquippedCardSkins(Arg.Any<int[]>()).Returns(_ => ReadEquippedCardSkins());
            return repository;
        }

        private IFriendshipRepository CreateFriendshipRepository()
        {
            IFriendshipRepository repository = Substitute.For<IFriendshipRepository>();
            repository.GetFriendsListByUserId(OtherUserId).Returns(_ => ReadFriends());
            repository.GetPendingFriendRequestsByUserIdAsync(OtherUserId)
                .Returns(_ => ReadRequestsAsync(DeletedUserId, OtherUserId));
            repository.GetSentFriendRequestsByUserIdAsync(OtherUserId)
                .Returns(_ => ReadRequestsAsync(OtherUserId, DeletedUserId));
            return repository;
        }

        private OwnPlayerProfile ReadOwnProfile()
        {
            ThrowWhenProfilesUnavailable();
            return new OwnPlayerProfile();
        }

        private EquippedCardSkinData[] ReadEquippedCardSkins()
        {
            ThrowWhenProfilesUnavailable();
            return new[]
            {
                new EquippedCardSkinData { ProfileOwnerUserId = DeletedUserId, CardSkin = CardSkin.Gold }
            };
        }

        private PlayerProfileImageData[] ReadImageReferences()
        {
            ThrowWhenProfilesUnavailable();
            return new[]
            {
                new PlayerProfileImageData { ProfileOwnerUserId = DeletedUserId, ProfileImageId = DeletedImageId }
            };
        }

        private IReadOnlyList<PlayerLevelRankingEntry> ReadLeaderboard()
        {
            ThrowWhenStorageUnavailable();
            return new[]
            {
                new PlayerLevelRankingEntry { IdUser = DeletedUserId },
                new PlayerLevelRankingEntry { IdUser = OtherUserId }
            };
        }

        private List<FriendSummaryData> ReadFriends()
        {
            ThrowWhenStorageUnavailable();
            return new List<FriendSummaryData> { new FriendSummaryData { IdUser = DeletedUserId } };
        }

        private Task<List<FriendRequestData>> ReadRequestsAsync(int senderUserId, int receiverUserId)
        {
            ThrowWhenStorageUnavailable();
            return Task.FromResult(new List<FriendRequestData>
            {
                new FriendRequestData { SenderIdUser = senderUserId, ReceiverIdUser = receiverUserId }
            });
        }

        private void ThrowWhenProfilesUnavailable()
        {
            if (!_isStorageAvailable)
            {
                throw new PlayerProfileUnavailableException();
            }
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
