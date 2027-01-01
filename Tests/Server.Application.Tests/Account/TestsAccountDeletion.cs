using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Application.UseCases;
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
        private const int UnauthenticatedUserId = 0;
        private const int ResetAuthorizationLifetimeMinutes = 5;
        private const int ChallengeLifetimeMinutes = 10;
        private const int DefaultTargetMissionCount = 1;
        private const int ExpectedSingleCallCount = 1;
        private const int ConcurrentRequestCount = 2;
        private const int OverlapWaitMilliseconds = 250;
        private const string AccountUsername = "FixtureOwner";
        private const string ResetAuthorizationToken = "fixture-reset";
        private static readonly string PasswordHash = new string('A', 64);
        private AccountDeletionDependencyContext _dependencies;
        private AccountDeletionUseCase _useCase;
        private AccountDeletionRequest _request;

        [SetUp]
        public void SetUp()
        {
            _dependencies = new AccountDeletionDependencyContext
            {
                AccountAccess = Substitute.For<IAccountAccessPolicy>(),
                Challenges = new FakeAccountCredentialChallengeStore(),
                Repository = Substitute.For<IAccountDeletionRepository>(),
                Participation = Substitute.For<IAccountParticipationGuard>(),
                Publisher = Substitute.For<IAccountDeletionPublisher>(),
                ProfileImages = Substitute.For<IProfileImageStorage>(),
                LastKnownAccountData = new LastKnownAccountDataRegistry()
            };
            _request = new AccountDeletionRequest
            {
                AccountSessionToken = "fixture-session",
                CurrentPasswordHash = PasswordHash
            };
            _dependencies.AccountAccess.ResolveUnbannedAccountUserId(_request.AccountSessionToken)
                .Returns(AccountUserId);
            _dependencies.AccountAccess.IsAccountOperationAllowed(AccountUserId, _request.AccountSessionToken)
                .Returns(true);
            _dependencies.Repository.AnonymizeAccount(AccountUserId, PasswordHash).Returns(
                AccountAnonymizationOutcome.CreateDeleted(Guid.Empty, new[] { OtherAccountUserId }));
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
            _dependencies.AccountAccess.ResolveUnbannedAccountUserId(_request.AccountSessionToken)
                .Returns(UnauthenticatedUserId);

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
                AccountAnonymizationOutcome.CreateRejected(AccountDeletionStatus.InvalidPassword));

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
        public void DeleteOwnAccount_CommittedDeletion_RevokesAccountSessionsOnce()
        {
            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.AccountAccess.ReceivedCalls().Count(call =>
                call.GetMethodInfo().Name == nameof(IAccountAccessPolicy.RevokeAccountSessions) &&
                (int)call.GetArguments()[0] == AccountUserId), Is.EqualTo(ExpectedSingleCallCount));
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_ConsumesOwnChallenge()
        {
            AccountEmailChallengeState ownChallenge = AddChallenge(AccountUserId);

            _useCase.DeleteOwnAccount(_request);

            Assert.That(ownChallenge.IsConsumed, Is.True);
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_PreservesOtherAccountChallenge()
        {
            AccountEmailChallengeState otherChallenge = AddChallenge(OtherAccountUserId);

            _useCase.DeleteOwnAccount(_request);

            Assert.That(otherChallenge.IsConsumed, Is.False);
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_RemovesResetAuthorization()
        {
            AddResetAuthorization();

            _useCase.DeleteOwnAccount(_request);

            Assert.That(_dependencies.Challenges.FindResetAuthorization(ResetAuthorizationToken), Is.Null);
        }

        [Test]
        public void DeleteOwnAccount_CommittedDeletion_PublishesAffectedAccounts()
        {
            int[] expectedAffectedAccounts = { OtherAccountUserId };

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
            using var pendingRequests = new CountdownEvent(ConcurrentRequestCount);
            _dependencies.AccountAccess.IsAccountOperationAllowed(AccountUserId, _request.AccountSessionToken)
                .Returns(_ => ReadDuringOverlap(() => isSessionAllowed, pendingRequests));
            _dependencies.AccountAccess.When(access => access.RevokeAccountSessions(AccountUserId))
                .Do(_ => isSessionAllowed = false);

            await Task.WhenAll(Task.Run(() => _useCase.DeleteOwnAccount(_request)),
                Task.Run(() => _useCase.DeleteOwnAccount(_request)));

            Assert.That(_dependencies.Repository.ReceivedCalls().Count(), Is.EqualTo(ExpectedSingleCallCount));
        }

        [TestCase((byte)3)]
        [TestCase((byte)4)]
        public void DeleteOwnAccount_AuthoritativeLobby_RejectsActiveParticipant(byte participantLimit)
        {
            IAuthenticatedAccountSessionRegistry sessions = Substitute.For<IAuthenticatedAccountSessionRegistry>();
            sessions.FindActiveUsername(AccountUserId).Returns(AccountUsername);
            ILobbyCodeGenerator codes = Substitute.For<ILobbyCodeGenerator>();
            codes.GenerateCode().Returns("ABCDE");
            var lobby = new global::Application.LobbyUseCase(new LobbyUseCaseDependencyContext
            {
                AccountSessions = sessions,
                LobbyCodeGenerator = codes,
                LobbyHostSelection = Substitute.For<ILobbyHostSelection>(),
                IdentifierGenerator = new SequentialIdentifierGenerator(),
                AccountOperations = _dependencies.Challenges
            }, Substitute.For<ILoggerService>());
            lobby.CreateLobby(AccountUserId, new LobbyConfiguration
            {
                PlayerLimit = participantLimit,
                TargetMissionCount = DefaultTargetMissionCount,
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
            AccountAnonymizationOutcome outcome = AccountAnonymizationOutcome.CreateDeleted(
                Guid.Empty, affectedAccounts);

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

            AccountAnonymizationOutcome outcome = AccountAnonymizationOutcome.CreateRejected(status);

            Assert.That(outcome.AffectedAccountUserIds, Is.Empty);
        }

        [Test]
        public void GetProfileImage_NoActiveReference_DoesNotReadStorage()
        {
            var images = new ProfileImageUseCase(new ProfileImageDependencyContext
            {
                PlayerProfileRepository = Substitute.For<IPlayerProfileRepository>(),
                ActiveProfileImageLookup = Substitute.For<IActiveProfileImageLookup>(),
                ProfileImageStorage = _dependencies.ProfileImages,
                ProfileImageProcessor = Substitute.For<IProfileImageProcessor>(),
                IdentifierGenerator = Substitute.For<IIdentifierGenerator>(),
                LastKnownAccountData = new LastKnownAccountDataRegistry()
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
            var policy = new global::Application.AccountAccessPolicy(new AccountAccessDependencyContext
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
            var policy = new global::Application.AccountAccessPolicy(new AccountAccessDependencyContext
            {
                UserRepository = Substitute.For<IUserRepository>(),
                AccountSessionRegistry = Substitute.For<IAuthenticatedAccountSessionRegistry>(),
                ChatInfractionRepository = Substitute.For<IChatInfractionRepository>(),
                SystemClock = Substitute.For<ISystemClock>()
            }, Substitute.For<ILoggerService>());

            string session = policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(session, Is.Null);
        }

        private static bool ReadDuringOverlap(Func<bool> readSessionAllowance, CountdownEvent pendingRequests)
        {
            bool isSessionAllowed = readSessionAllowance();
            // Holds the first request until the second one arrives, which can only happen without the account lock.
            pendingRequests.Signal();
            pendingRequests.Wait(OverlapWaitMilliseconds);
            return isSessionAllowed;
        }

        private void AddResetAuthorization()
        {
            var authorization = new AccountPasswordResetAuthorizationState
            {
                AccountUserId = AccountUserId,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(ResetAuthorizationLifetimeMinutes)
            };
            _dependencies.Challenges.ExecuteUnderStateLock(() =>
                _dependencies.Challenges.AddResetAuthorization(ResetAuthorizationToken, authorization));
        }

        private AccountEmailChallengeState AddChallenge(int accountUserId)
        {
            var challenge = new AccountEmailChallengeState
            {
                ChallengeId = Guid.NewGuid(),
                AccountUserId = accountUserId,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(ChallengeLifetimeMinutes)
            };
            _dependencies.Challenges.ExecuteUnderStateLock(() => _dependencies.Challenges.AddChallenge(challenge));
            return challenge;
        }
    }
}
