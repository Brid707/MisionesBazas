using System;
using Application;
using Application.Models;
using Application.Ports;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.Account
{
    [TestFixture]
    public sealed class TestsAccountAccessPolicy
    {
        private const int UnauthenticatedUserId = 0;
        private const int NegativeUserId = -1;
        private const int AccountUserId = 42;
        private const int DifferentUserId = 99;
        private const int OneHourOffset = 1;
        private const string AccountUsername = "SessionOwner";
        private const string StorageFailureMessage = "Simulated storage failure.";
        private const string ValidSessionToken = "session-token-42";
        private const string UnknownSessionToken = "unknown-session-token";

        private static readonly DateTime ReferenceUtc = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

        private IAuthenticatedAccountSessionRegistry _sessionRegistry;
        private IChatInfractionRepository _infractionRepository;
        private IUserRepository _userRepository;
        private ISystemClock _systemClock;
        private ILoggerService _logger;
        private AccountAccessPolicy _policy;

        [SetUp]
        public void SetUp()
        {
            _sessionRegistry = Substitute.For<IAuthenticatedAccountSessionRegistry>();
            _infractionRepository = Substitute.For<IChatInfractionRepository>();
            _userRepository = Substitute.For<IUserRepository>();
            _userRepository.GetUserById(AccountUserId).Returns(new UserAccount { Username = AccountUsername });
            _systemClock = Substitute.For<ISystemClock>();
            _logger = Substitute.For<ILoggerService>();
            _systemClock.UtcNow.Returns(ReferenceUtc);
            AccountAccessDependencyContext dependencies = new AccountAccessDependencyContext
            {
                AccountSessionRegistry = _sessionRegistry,
                ChatInfractionRepository = _infractionRepository,
                UserRepository = _userRepository,
                AccountOperations = new PassThroughAccountOperationLock(),
                SystemClock = _systemClock
            };
            _policy = new AccountAccessPolicy(dependencies, _logger);
        }

        [Test]
        public void GetAccountBanState_ValidAccountUserId_ReturnsRepositoryState()
        {
            ChatAccountInfractionState expectedState = ChatAccountInfractionState.CreatePermanentlyBanned();
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(expectedState);

            ChatAccountInfractionState banState = _policy.GetAccountBanState(AccountUserId);

            Assert.That(banState, Is.SameAs(expectedState));
        }

        [Test]
        public void CreateAllowedAccountSession_CleanAccount_ReturnsCreatedSessionToken()
        {
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(new ChatAccountInfractionState());
            _sessionRegistry.CreateAccountSession(AccountUserId, AccountUsername).Returns(ValidSessionToken);

            string sessionToken = _policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(sessionToken, Is.EqualTo(ValidSessionToken));
        }

        [Test]
        public void CreateAllowedAccountSession_ExpiredTemporaryBan_ReturnsCreatedSessionToken()
        {
            ChatAccountInfractionState expiredState =
                ChatAccountInfractionState.CreateTemporarilyBanned(ReferenceUtc);
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(expiredState);
            _sessionRegistry.CreateAccountSession(AccountUserId, AccountUsername).Returns(ValidSessionToken);

            string sessionToken = _policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(sessionToken, Is.EqualTo(ValidSessionToken));
        }

        [Test]
        public void CreateAllowedAccountSession_ActiveTemporaryBan_ReturnsNull()
        {
            ChatAccountInfractionState bannedState =
                ChatAccountInfractionState.CreateTemporarilyBanned(ReferenceUtc.AddHours(OneHourOffset));
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(bannedState);

            string sessionToken = _policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(sessionToken, Is.Null);
        }

        [Test]
        public void CreateAllowedAccountSession_ActiveTemporaryBan_DoesNotCreateSessionInRegistry()
        {
            bool hasCreatedSession = false;
            ChatAccountInfractionState bannedState =
                ChatAccountInfractionState.CreateTemporarilyBanned(ReferenceUtc.AddHours(OneHourOffset));
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(bannedState);
            _sessionRegistry.When(registry => registry.CreateAccountSession(AccountUserId, Arg.Any<string>()))
                .Do(_ => hasCreatedSession = true);

            _policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(hasCreatedSession, Is.False);
        }

        [Test]
        public void CreateAllowedAccountSession_PermanentlyBannedAccount_ReturnsNull()
        {
            ChatAccountInfractionState bannedState = ChatAccountInfractionState.CreatePermanentlyBanned();
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(bannedState);

            string sessionToken = _policy.CreateAllowedAccountSession(AccountUserId);

            Assert.That(sessionToken, Is.Null);
        }

        [Test]
        public void ResolveAllowedAccountUserId_ValidSession_ReturnsAccountUserId()
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);

            int resolvedUserId = _policy.ResolveAllowedAccountUserId(ValidSessionToken);

            Assert.That(resolvedUserId, Is.EqualTo(AccountUserId));
        }

        [Test]
        public void ResolveAllowedAccountUserId_ValidSession_DoesNotQueryStorage()
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);

            _policy.ResolveAllowedAccountUserId(ValidSessionToken);

            Assert.That(_infractionRepository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void ResolveAllowedAccountUserId_UnknownSessionToken_ReturnsUnauthenticatedUserId()
        {
            _sessionRegistry.ResolveAccountUserId(UnknownSessionToken).Returns(UnauthenticatedUserId);

            int resolvedUserId = _policy.ResolveAllowedAccountUserId(UnknownSessionToken);

            Assert.That(resolvedUserId, Is.EqualTo(UnauthenticatedUserId));
        }

        [Test]
        public void ResolveUnbannedAccountUserId_UnknownSessionToken_DoesNotQueryInfractionRepository()
        {
            bool hasQueriedInfractions = false;
            _sessionRegistry.ResolveAccountUserId(UnknownSessionToken).Returns(UnauthenticatedUserId);
            _infractionRepository.When(repository => repository.GetAccountInfractionState(Arg.Any<int>()))
                .Do(_ => hasQueriedInfractions = true);

            _policy.ResolveUnbannedAccountUserId(UnknownSessionToken);

            Assert.That(hasQueriedInfractions, Is.False);
        }

        [Test]
        public void ResolveUnbannedAccountUserId_ValidSessionActiveTemporaryBan_ReturnsUnauthenticatedUserId()
        {
            ChatAccountInfractionState bannedState =
                ChatAccountInfractionState.CreateTemporarilyBanned(ReferenceUtc.AddHours(OneHourOffset));
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(bannedState);

            int resolvedUserId = _policy.ResolveUnbannedAccountUserId(ValidSessionToken);

            Assert.That(resolvedUserId, Is.EqualTo(UnauthenticatedUserId));
        }

        [Test]
        public void ResolveUnbannedAccountUserId_ValidSessionPermanentBan_ReturnsUnauthenticatedUserId()
        {
            ChatAccountInfractionState bannedState = ChatAccountInfractionState.CreatePermanentlyBanned();
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(bannedState);

            int resolvedUserId = _policy.ResolveUnbannedAccountUserId(ValidSessionToken);

            Assert.That(resolvedUserId, Is.EqualTo(UnauthenticatedUserId));
        }

        [Test]
        public void ResolveUnbannedAccountUserId_ValidSessionCleanAccount_ReturnsAccountUserId()
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(new ChatAccountInfractionState());

            int resolvedUserId = _policy.ResolveUnbannedAccountUserId(ValidSessionToken);

            Assert.That(resolvedUserId, Is.EqualTo(AccountUserId));
        }

        [Test]
        public void ResolveUnbannedAccountUserId_StorageUnavailable_PropagatesFailure()
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);
            _infractionRepository.GetAccountInfractionState(AccountUserId)
                .Returns(_ => throw new ChatModerationPersistenceException(StorageFailureMessage));

            TestDelegate resolution = () => _policy.ResolveUnbannedAccountUserId(ValidSessionToken);

            Assert.That(resolution, Throws.TypeOf<ChatModerationPersistenceException>());
        }

        [Test]
        public void IsAccountOperationAllowed_MatchingAllowedSession_ReturnsTrue()
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);

            bool isAllowed = _policy.IsAccountOperationAllowed(AccountUserId, ValidSessionToken);

            Assert.That(isAllowed, Is.True);
        }

        [TestCase(UnauthenticatedUserId)]
        [TestCase(NegativeUserId)]
        public void IsAccountOperationAllowed_NonPositiveUserId_ReturnsFalse(int candidateUserId)
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(candidateUserId);

            bool isAllowed = _policy.IsAccountOperationAllowed(candidateUserId, ValidSessionToken);

            Assert.That(isAllowed, Is.False);
        }

        [Test]
        public void IsAccountOperationAllowed_SessionBelongsToDifferentUser_ReturnsFalse()
        {
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(DifferentUserId);

            bool isAllowed = _policy.IsAccountOperationAllowed(AccountUserId, ValidSessionToken);

            Assert.That(isAllowed, Is.False);
        }

        [Test]
        public void IsAccountOperationAllowed_BannedAccountWithValidSession_ReturnsTrue()
        {
            ChatAccountInfractionState bannedState = ChatAccountInfractionState.CreatePermanentlyBanned();
            _sessionRegistry.ResolveAccountUserId(ValidSessionToken).Returns(AccountUserId);
            _infractionRepository.GetAccountInfractionState(AccountUserId).Returns(bannedState);

            bool isAllowed = _policy.IsAccountOperationAllowed(AccountUserId, ValidSessionToken);

            Assert.That(isAllowed, Is.True);
        }

        [Test]
        public void RevokeAccountSessions_ValidUserId_DelegatesToSessionRegistry()
        {
            int revokedUserId = UnauthenticatedUserId;
            _sessionRegistry.When(registry => registry.RevokeAccountSessions(Arg.Any<int>()))
                .Do(callInfo => revokedUserId = callInfo.Arg<int>());

            _policy.RevokeAccountSessions(AccountUserId);

            Assert.That(revokedUserId, Is.EqualTo(AccountUserId));
        }

        private sealed class PassThroughAccountOperationLock : IAccountOperationLock
        {
            public T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation)
            {
                return operation();
            }
        }
    }
}
