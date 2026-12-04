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
    public sealed class TestsUserLoginUseCase
    {
        private const int AccountUserId = 15;
        private const int SevenDaysOffset = 7;
        private const string EmptyText = "";
        private const string WhitespaceText = "   ";
        private const string ValidUsername = "Captain_01";
        private const string ValidEmail = "captain@example.com";
        private const string StoredLowerHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string SubmittedUpperHash = "0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF";
        private const string WrongHash = "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff";
        private const string IssuedSessionToken = "issued-session-token";

        private static readonly DateTime ReferenceUtc = new DateTime(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);

        private IUserRepository _userRepository;
        private IAccountCredentialRepository _credentialRepository;
        private IAccountAccessPolicy _accountAccessPolicy;
        private ISystemClock _systemClock;
        private ILoggerService _logger;
        private UserLoginUseCase _useCase;

        [SetUp]
        public void SetUp()
        {
            _userRepository = Substitute.For<IUserRepository>();
            _credentialRepository = Substitute.For<IAccountCredentialRepository>();
            _accountAccessPolicy = Substitute.For<IAccountAccessPolicy>();
            _systemClock = Substitute.For<ISystemClock>();
            _logger = Substitute.For<ILoggerService>();
            _systemClock.UtcNow.Returns(ReferenceUtc);
            UserLoginDependencies dependencies = new UserLoginDependencies
            {
                UserRepository = _userRepository,
                CredentialRepository = _credentialRepository,
                AccountAccessPolicy = _accountAccessPolicy,
                SystemClock = _systemClock
            };
            _useCase = new UserLoginUseCase(dependencies, _logger);
        }

        [TestCase(null, StoredLowerHash)]
        [TestCase(EmptyText, StoredLowerHash)]
        [TestCase(WhitespaceText, StoredLowerHash)]
        [TestCase(ValidEmail, null)]
        [TestCase(ValidEmail, EmptyText)]
        [TestCase(ValidEmail, WhitespaceText)]
        public void AuthenticateUser_MissingCredentials_ReturnsNull(string email, string passwordHash)
        {
            string candidateEmail = email;

            AuthenticatedUserData result = _useCase.AuthenticateUser(candidateEmail, passwordHash);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void AuthenticateUser_BlankEmail_DoesNotQueryUserRepository()
        {
            bool hasQueriedRepository = false;
            _userRepository.When(repository => repository.GetUserByEmail(Arg.Any<string>()))
                .Do(_ => hasQueriedRepository = true);

            _useCase.AuthenticateUser(WhitespaceText, StoredLowerHash);

            Assert.That(hasQueriedRepository, Is.False);
        }

        [Test]
        public void AuthenticateUser_UserNotFound_ReturnsNull()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns((UserAccount)null);

            AuthenticatedUserData result = _useCase.AuthenticateUser(ValidEmail, StoredLowerHash);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void AuthenticateUser_PasswordHashMismatch_ReturnsNull()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns(CreateAccount());

            AuthenticatedUserData result = _useCase.AuthenticateUser(ValidEmail, WrongHash);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void AuthenticateUser_CaseInsensitiveMatchingHashAndVerifiedEmail_ReturnsVerifiedUser()
        {
            ConfigureVerifiedAccount();

            AuthenticatedUserData result = _useCase.AuthenticateUser(ValidEmail, SubmittedUpperHash);

            Assert.That(result.IsEmailVerified, Is.True);
        }

        [Test]
        public void AuthenticateUser_MatchingHashAndVerifiedEmail_ReturnsExpectedUserId()
        {
            ConfigureVerifiedAccount();

            AuthenticatedUserData result = _useCase.AuthenticateUser(ValidEmail, StoredLowerHash);

            Assert.That(result.IdUser, Is.EqualTo(AccountUserId));
        }

        [Test]
        public void AuthenticateUser_MatchingHashAndVerifiedEmail_UpdatesLastLogin()
        {
            bool hasUpdatedLastLogin = false;
            ConfigureVerifiedAccount();
            _userRepository.When(repository => repository.UpdateLastLogin(AccountUserId))
                .Do(_ => hasUpdatedLastLogin = true);

            _useCase.AuthenticateUser(ValidEmail, StoredLowerHash);

            Assert.That(hasUpdatedLastLogin, Is.True);
        }

        [Test]
        public void AuthenticateUser_MatchingHashAndUnverifiedEmail_ReturnsUnverifiedUser()
        {
            ConfigureUnverifiedAccount();

            AuthenticatedUserData result = _useCase.AuthenticateUser(ValidEmail, StoredLowerHash);

            Assert.That(result.IsEmailVerified, Is.False);
        }

        [Test]
        public void AuthenticateUser_MatchingHashAndUnverifiedEmail_DoesNotUpdateLastLogin()
        {
            bool hasUpdatedLastLogin = false;
            ConfigureUnverifiedAccount();
            _userRepository.When(repository => repository.UpdateLastLogin(Arg.Any<int>()))
                .Do(_ => hasUpdatedLastLogin = true);

            _useCase.AuthenticateUser(ValidEmail, StoredLowerHash);

            Assert.That(hasUpdatedLastLogin, Is.False);
        }

        [Test]
        public void IsLoginSuccessful_VerifiedAccount_ReturnsTrue()
        {
            ConfigureVerifiedAccount();

            bool isSuccessful = _useCase.IsLoginSuccessful(ValidEmail, StoredLowerHash);

            Assert.That(isSuccessful, Is.True);
        }

        [Test]
        public void IsLoginSuccessful_UnverifiedAccount_ReturnsFalse()
        {
            ConfigureUnverifiedAccount();

            bool isSuccessful = _useCase.IsLoginSuccessful(ValidEmail, StoredLowerHash);

            Assert.That(isSuccessful, Is.False);
        }

        [Test]
        public void IsLoginSuccessful_InvalidCredentials_ReturnsFalse()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns(CreateAccount());

            bool isSuccessful = _useCase.IsLoginSuccessful(ValidEmail, WrongHash);

            Assert.That(isSuccessful, Is.False);
        }

        [Test]
        public void AuthenticateSession_InvalidCredentials_ReturnsInvalidCredentialsStatus()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns((UserAccount)null);

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.Status, Is.EqualTo(LoginAuthenticationStatus.InvalidCredentials));
        }

        [Test]
        public void AuthenticateSession_UnverifiedEmail_ReturnsEmailVerificationRequiredStatus()
        {
            ConfigureUnverifiedAccount();

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.Status, Is.EqualTo(LoginAuthenticationStatus.EmailVerificationRequired));
        }

        [Test]
        public void AuthenticateSession_UnverifiedEmail_DoesNotCreateAccountSession()
        {
            bool hasCreatedSession = false;
            ConfigureUnverifiedAccount();
            _accountAccessPolicy.When(policy => policy.CreateAllowedAccountSession(Arg.Any<int>()))
                .Do(_ => hasCreatedSession = true);

            _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(hasCreatedSession, Is.False);
        }

        [Test]
        public void AuthenticateSession_VerifiedAllowedAccount_ReturnsSucceededStatus()
        {
            ConfigureVerifiedAccount();
            _accountAccessPolicy.CreateAllowedAccountSession(AccountUserId).Returns(IssuedSessionToken);

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.Status, Is.EqualTo(LoginAuthenticationStatus.Succeeded));
        }

        [Test]
        public void AuthenticateSession_VerifiedAllowedAccount_AttachesIssuedSessionToken()
        {
            ConfigureVerifiedAccount();
            _accountAccessPolicy.CreateAllowedAccountSession(AccountUserId).Returns(IssuedSessionToken);

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.AccountSessionToken, Is.EqualTo(IssuedSessionToken));
        }

        [Test]
        public void AuthenticateSession_BannedVerifiedAccount_ReturnsAccountBannedStatus()
        {
            ConfigureBannedVerifiedAccount(false, ReferenceUtc.AddDays(SevenDaysOffset));

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.Status, Is.EqualTo(LoginAuthenticationStatus.AccountBanned));
        }

        [Test]
        public void AuthenticateSession_PermanentlyBannedAccount_SetsIsPermanentBanTrue()
        {
            ConfigureBannedVerifiedAccount(true, null);

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.IsPermanentBan, Is.True);
        }

        [Test]
        public void AuthenticateSession_TemporarilyBannedAccount_PreservesBanEndTimestamp()
        {
            DateTime expectedBanEndUtc = ReferenceUtc.AddDays(SevenDaysOffset);
            ConfigureBannedVerifiedAccount(false, expectedBanEndUtc);

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.BanEndsAtUtc, Is.EqualTo(expectedBanEndUtc));
        }

        [Test]
        public void AuthenticateSession_BannedVerifiedAccount_RecordsClockEvaluatedAtUtc()
        {
            ConfigureBannedVerifiedAccount(false, ReferenceUtc.AddDays(SevenDaysOffset));

            LoginAuthenticationOutcome outcome = _useCase.AuthenticateSession(ValidEmail, StoredLowerHash);

            Assert.That(outcome.EvaluatedAtUtc, Is.EqualTo(ReferenceUtc));
        }

        private static UserAccount CreateAccount()
        {
            return new UserAccount
            {
                IdUser = AccountUserId,
                Username = ValidUsername,
                Email = ValidEmail,
                PasswordHash = StoredLowerHash
            };
        }

        private void ConfigureVerifiedAccount()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns(CreateAccount());
            _credentialRepository.IsEmailVerified(AccountUserId).Returns(true);
        }

        private void ConfigureUnverifiedAccount()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns(CreateAccount());
            _credentialRepository.IsEmailVerified(AccountUserId).Returns(false);
        }

        private void ConfigureBannedVerifiedAccount(bool isPermanentBan, DateTime? banEndsAtUtc)
        {
            ConfigureVerifiedAccount();
            _accountAccessPolicy.CreateAllowedAccountSession(AccountUserId).Returns((string)null);
            _accountAccessPolicy.GetAccountBanState(AccountUserId).Returns(new ChatAccountInfractionState
            {
                IsChatAccountPermanentlyBanned = isPermanentBan,
                ChatAccountBanEndsAtUtc = banEndsAtUtc
            });
        }
    }
}
