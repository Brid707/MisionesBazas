using System;
using System.Linq;
using System.Threading.Tasks;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsAccountDeletion
    {
        private const int AccountUserId = 7;
        private const int OtherAccountUserId = 9;
        private static readonly string PasswordHash = new string('A', 64);
        private AccountDeletionDependencies _dependencies;
        private AccountDeletionUseCase _useCase;
        private AccountDeletionRequest _request;

        [SetUp]
        public void SetUp()
        {
            _dependencies = new AccountDeletionDependencies
            {
                AccountAccess = Substitute.For<IAccountAccessPolicy>(),
                Challenges = new MemoryAccountCredentialChallengeStore(),
                Repository = Substitute.For<IAccountDeletionRepository>(),
                Participation = Substitute.For<IAccountParticipationGuard>(),
                Publisher = Substitute.For<IAccountDeletionPublisher>(),
                ProfileImages = Substitute.For<IProfileImageStorage>()
            };
            _request = new AccountDeletionRequest
            {
                AccountSessionToken = "fixture-session",
                CurrentPasswordHash = PasswordHash
            };
            _dependencies.AccountAccess.ResolveAllowedAccountUserId(_request.AccountSessionToken)
                .Returns(AccountUserId);
            _dependencies.AccountAccess.IsAccountOperationAllowed(AccountUserId, _request.AccountSessionToken)
                .Returns(true);
            _dependencies.Repository.AnonymizeAccount(AccountUserId, PasswordHash).Returns(
                AccountAnonymizationOutcome.Deleted(Guid.Empty, new[]
            {
                OtherAccountUserId
            }));
            _useCase = new AccountDeletionUseCase(_dependencies, Substitute.For<ILoggerService>());
        }

        [Test]
        public void DeleteOwnAccount_NullRequest_RejectsWithoutPersistence()
        {
            AccountDeletionRequest request = null;

            _useCase.DeleteOwnAccount(request);

            Assert.That(_dependencies.Repository.ReceivedCalls(), Is.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("invalid-hash")]
        public void DeleteOwnAccount_InvalidHash_RejectsRequest(string passwordHash)
        {
            _request.CurrentPasswordHash = passwordHash;

            AccountDeletionStatus status = _useCase.DeleteOwnAccount(_request);

            Assert.That(status, Is.EqualTo(AccountDeletionStatus.InvalidRequest));
        }

        [Test]
        public void DeleteOwnAccount_GuestSession_RejectsWithoutPersistence()
        {
            _dependencies.AccountAccess.ResolveAllowedAccountUserId(_request.AccountSessionToken).Returns(0);

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void DeleteOwnAccount_ActiveLobby_RejectsWithoutPersistence()
        {
            _dependencies.Participation.HasActiveParticipation(AccountUserId).Returns(true);

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void DeleteOwnAccount_InvalidPassword_DoesNotPublishDeletion()
        {
            _dependencies.Repository.AnonymizeAccount(AccountUserId, PasswordHash).Returns(
                AccountAnonymizationOutcome.Rejected(AccountDeletionStatus.InvalidPassword));

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Publisher.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void DeleteOwnAccount_AuthenticatedRequest_UsesSessionOwner()
        {
            int expectedAccountUserId = AccountUserId;

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Repository.ReceivedCalls().Single().GetArguments()[0],
                Is.EqualTo(expectedAccountUserId));
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_RevokesSessions()
        {
            int expectedAccountUserId = AccountUserId;

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.AccountAccess.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IAccountAccessPolicy.RevokeAccountSessions) &&
                (int)call.GetArguments()[0] == expectedAccountUserId), Is.EqualTo(1));
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_ConsumesOwnChallenges()
        {
            AccountEmailChallengeState challenge = AddChallenge(AccountUserId);

            _useCase.DeleteOwnAccount(_request);

            Assert.That(challenge.IsConsumed, Is.True);
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_PreservesOtherChallenges()
        {
            AccountEmailChallengeState challenge = AddChallenge(OtherAccountUserId);

            _useCase.DeleteOwnAccount(_request);

            Assert.That(challenge.IsConsumed, Is.False);
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_RemovesResetAuthorizations()
        {
            _dependencies.Challenges.ExecuteUnderStateLock(() =>
                _dependencies.Challenges.AddResetAuthorization("fixture-reset",
                    new AccountPasswordResetAuthorizationState
                {
                    AccountUserId = AccountUserId,
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
                }));

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Challenges.FindResetAuthorization("fixture-reset"), Is.Null);
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_PublishesAffectedAccounts()
        {
            int[] expectedAffectedAccounts =
            {
                OtherAccountUserId
            };

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Publisher.ReceivedCalls().Single().GetArguments()[1],
                Is.EqualTo(expectedAffectedAccounts));
        }

        [TestCase(false, AccountDeletionStatus.Unavailable)]
        [TestCase(true, AccountDeletionStatus.ResultUnconfirmed)]
        public void DeleteOwnAccount_PersistenceFailure_DistinguishesCommitUncertainty(bool hasCommitStarted,
            AccountDeletionStatus expectedStatus)
        {
            _dependencies.Repository.AnonymizeAccount(AccountUserId, PasswordHash).Returns(_ =>
                throw new AccountDeletionPersistenceException("fixture", new InvalidOperationException(),
                    hasCommitStarted));

            AccountDeletionStatus status = _useCase.DeleteOwnAccount(_request);

            Assert.That(status, Is.EqualTo(expectedStatus));
        }

        [Test]
        public void DeleteOwnAccount_DatabaseUnavailable_DoesNotPublishDeletion()
        {
            _dependencies.Repository.AnonymizeAccount(AccountUserId, PasswordHash).Returns(_ =>
                throw new AccountDeletionPersistenceException("fixture"));

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Publisher.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task DeleteOwnAccount_ConcurrentRequests_CommitsOnlyOnceAsync()
        {
            bool isSessionAllowed = true;
            _dependencies.AccountAccess.IsAccountOperationAllowed(AccountUserId, _request.AccountSessionToken)
                .Returns(_ => isSessionAllowed);
            _dependencies.AccountAccess.When(access => access.RevokeAccountSessions(AccountUserId))
                .Do(_ => isSessionAllowed = false);

            await Task.WhenAll(Task.Run(() => _useCase.DeleteOwnAccount(_request)),
                Task.Run(() => _useCase.DeleteOwnAccount(_request)));

            Assert.That(_dependencies.Repository.ReceivedCalls().Count(), Is.EqualTo(1));
        }

        [TestCase((byte)3)]
        [TestCase((byte)4)]
        public void DeleteOwnAccount_AuthoritativeLobby_RejectsActiveParticipant(byte participantLimit)
        {
            IUserRepository users = Substitute.For<IUserRepository>();
            users.GetUserById(AccountUserId).Returns(new UserAccount
            {
                IdUser = AccountUserId,
                Username = "FixtureOwner",
                Status = 1
            });
            ILobbyCodeGenerator codes = Substitute.For<ILobbyCodeGenerator>();
            codes.GenerateCode().Returns("ABCDE");
            var lobby = new global::Application.LobbyUseCase(new LobbyUseCaseDependencies
            {
                UserRepository = users,
                LobbyCodeGenerator = codes,
                LobbyHostSelection = Substitute.For<ILobbyHostSelection>(),
                AccountOperations = _dependencies.Challenges
            }, Substitute.For<ILoggerService>());
            lobby.CreateLobby(AccountUserId, new LobbyConfiguration
            {
                PlayerLimit = participantLimit,
                TargetMissionCount = 1,
                IsPrivate = true
            });
            _dependencies.Participation = lobby;

            AccountDeletionStatus status = _useCase.DeleteOwnAccount(_request);

            Assert.That(status, Is.EqualTo(AccountDeletionStatus.ActiveParticipation));
        }

        [Test]
        public void DeleteOwnAccount_PhotoCleanupFailure_PreservesCommittedSuccess()
        {
            _dependencies.ProfileImages.When(images => images.DeleteProfileImage(Arg.Any<Guid>()))
                .Do(_ => throw new ProfileImageException("fixture-storage-failure"));

            AccountDeletionStatus status = _useCase.DeleteOwnAccount(_request);

            Assert.That(status, Is.EqualTo(AccountDeletionStatus.Deleted));
        }

        [Test]
        public void Deleted_ChangedInputArray_PreservesAffectedAccounts()
        {
            int[] affectedAccounts =
            {
                OtherAccountUserId
            };
            AccountAnonymizationOutcome outcome = AccountAnonymizationOutcome.Deleted(Guid.Empty, affectedAccounts);

            affectedAccounts[0] = AccountUserId;

            Assert.That(outcome.AffectedAccountUserIds, Is.EqualTo(new[]
            {
                OtherAccountUserId
            }));
        }

        [Test]
        public void Rejected_InvalidPassword_DoesNotCarryCleanupTargets()
        {
            AccountDeletionStatus status = AccountDeletionStatus.InvalidPassword;

            AccountAnonymizationOutcome outcome = AccountAnonymizationOutcome.Rejected(status);

            Assert.That(outcome.AffectedAccountUserIds, Is.Empty);
        }

        [Test]
        public void GetProfileImage_NoActiveReference_DoesNotReadStorage()
        {
            IPlayerProfileRepository profiles = Substitute.For<IPlayerProfileRepository, IActiveProfileImageLookup>();
            var images = new ProfileImageUseCase(new ProfileImageDependencies
            {
                PlayerProfileRepository = profiles,
                ProfileImageStorage = _dependencies.ProfileImages,
                ProfileImageProcessor = Substitute.For<IProfileImageProcessor>(),
                IdentifierGenerator = Substitute.For<IIdentifierGenerator>()
            });

            try
            {
                images.GetProfileImage(Guid.NewGuid());
            }
            catch (ProfileImageException)
            {
                // An unavailable image is rejected before its bytes are opened.
            }

            Assert.That(_dependencies.ProfileImages.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void CreateAllowedAccountSession_DeletedAccount_RejectsOldLoginResult()
        {
            var policy = new global::Application.AccountAccessPolicy(new AccountAccessDependencies
            {
                UserRepository = Substitute.For<IUserRepository>(),
                AccountOperations = _dependencies.Challenges,
                AccountSessionRegistry = Substitute.For<IAuthenticatedAccountSessionRegistry>(),
                ChatInfractionRepository = Substitute.For<IChatInfractionRepository>(),
                SystemClock = Substitute.For<ISystemClock>()
            }, Substitute.For<ILoggerService>());

            string session = policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(session, Is.Null);
        }

        [Test]
        public void CreateAllowedAccountSession_MissingSynchronization_FailsClosed()
        {
            var policy = new global::Application.AccountAccessPolicy(new AccountAccessDependencies
            {
                UserRepository = Substitute.For<IUserRepository>(),
                AccountSessionRegistry = Substitute.For<IAuthenticatedAccountSessionRegistry>(),
                ChatInfractionRepository = Substitute.For<IChatInfractionRepository>(),
                SystemClock = Substitute.For<ISystemClock>()
            }, Substitute.For<ILoggerService>());

            string session = policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(session, Is.Null);
        }

        private AccountEmailChallengeState AddChallenge(int accountUserId)
        {
            var challenge = new AccountEmailChallengeState
            {
                ChallengeId = Guid.NewGuid(),
                AccountUserId = accountUserId,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10)
            };
            _dependencies.Challenges.ExecuteUnderStateLock(() => _dependencies.Challenges.AddChallenge(challenge));
            return challenge;
        }
    }
}
