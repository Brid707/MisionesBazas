using System;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.Account
{
    [TestFixture]
    public sealed class TestsAccountManagementUseCase
    {
        private const int ErrorCodeSuccess = 0;
        private const int ErrorCodeValidationFailed = 101;
        private const int ErrorCodePersistenceFailure = 201;
        private const int ErrorCodeEmailAlreadyRegistered = 1019;
        private const int ErrorCodeUsernameAlreadyRegistered = 1020;
        private const int ErrorCodePermanentlyBlockedEmail = 1022;

        private const byte ExpectedActiveStatus = 1;
        private const int ZeroUserId = 0;
        private const int NegativeUserId = -5;
        private const int CreatedUserId = 77;

        private const string ValidUsername = "Navigator_01";
        private const string PaddedUsername = "  Navigator_01  ";
        private const string InvalidShortUsername = "ab";
        private const string ValidEmail = "navigator@example.com";
        private const string PaddedEmail = "  navigator@example.com  ";
        private const string InvalidEmail = "invalid-email";
        private const string ValidPasswordHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string PaddedPasswordHash =
            "  0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef  ";
        private const string InvalidPasswordHash = "short-hash";
        private const string BlockedEmailMessage = "AccountEmailPermanentlyBlocked";

        private static readonly DateTime ReferenceUtc = new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc);

        private IUserRepository _userRepository;
        private IBlockedAccountEmailRepository _blockedEmailRepository;
        private ISystemClock _systemClock;
        private ILoggerService _logger;
        private AccountManagementUseCase _useCase;

        [SetUp]
        public void SetUp()
        {
            _userRepository = Substitute.For<IUserRepository>();
            _blockedEmailRepository = Substitute.For<IBlockedAccountEmailRepository>();
            _systemClock = Substitute.For<ISystemClock>();
            _logger = Substitute.For<ILoggerService>();
            _systemClock.UtcNow.Returns(ReferenceUtc);
            AccountManagementDependencyContext dependencies = new AccountManagementDependencyContext
            {
                UserRepository = _userRepository,
                BlockedAccountEmailRepository = _blockedEmailRepository,
                SystemClock = _systemClock
            };
            _useCase = new AccountManagementUseCase(dependencies, _logger);
        }

        [TestCase(InvalidShortUsername, ValidEmail, ValidPasswordHash)]
        [TestCase(ValidUsername, InvalidEmail, ValidPasswordHash)]
        [TestCase(ValidUsername, ValidEmail, InvalidPasswordHash)]
        [TestCase(null, ValidEmail, ValidPasswordHash)]
        public void RegisterUser_InvalidRegistrationInput_ReturnsValidationErrorCode(string username, string email,
            string passwordHash)
        {
            string candidateUsername = username;

            UserRegistrationOutcome outcome = _useCase.RegisterUser(candidateUsername, email, passwordHash);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeValidationFailed));
        }

        [Test]
        public void RegisterUser_InvalidRegistrationInput_DoesNotQueryBlockedEmailRepository()
        {
            bool hasCheckedBlockedEmail = false;
            _blockedEmailRepository.When(repository => repository.IsAccountEmailPermanentlyBlocked(Arg.Any<string>()))
                .Do(_ => hasCheckedBlockedEmail = true);

            _useCase.RegisterUser(InvalidShortUsername, ValidEmail, ValidPasswordHash);

            Assert.That(hasCheckedBlockedEmail, Is.False);
        }

        [Test]
        public void RegisterUser_PermanentlyBlockedEmail_ReturnsBlockedEmailErrorCode()
        {
            _blockedEmailRepository.IsAccountEmailPermanentlyBlocked(ValidEmail).Returns(true);

            UserRegistrationOutcome outcome = _useCase.RegisterUser(ValidUsername, ValidEmail, ValidPasswordHash);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodePermanentlyBlockedEmail));
        }

        [Test]
        public void RegisterUser_PermanentlyBlockedEmail_ReturnsExpectedBlockedMessage()
        {
            _blockedEmailRepository.IsAccountEmailPermanentlyBlocked(ValidEmail).Returns(true);

            UserRegistrationOutcome outcome = _useCase.RegisterUser(ValidUsername, ValidEmail, ValidPasswordHash);

            Assert.That(outcome.Message, Is.EqualTo(BlockedEmailMessage));
        }

        [Test]
        public void RegisterUser_EmailAlreadyRegistered_ReturnsEmailAlreadyRegisteredErrorCode()
        {
            _userRepository.GetUserByEmail(ValidEmail).Returns(new UserAccount { Email = ValidEmail });

            UserRegistrationOutcome outcome = _useCase.RegisterUser(ValidUsername, ValidEmail, ValidPasswordHash);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeEmailAlreadyRegistered));
        }

        [Test]
        public void RegisterUser_UsernameAlreadyRegistered_ReturnsUsernameAlreadyRegisteredErrorCode()
        {
            _userRepository.GetUserByUsername(ValidUsername).Returns(new UserAccount { Username = ValidUsername });

            UserRegistrationOutcome outcome = _useCase.RegisterUser(ValidUsername, ValidEmail, ValidPasswordHash);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeUsernameAlreadyRegistered));
        }

        [Test]
        public void RegisterUser_ValidPaddedInput_ReturnsSuccessOutcome()
        {
            _userRepository.CreateUser(Arg.Any<UserAccount>(), ValidUsername).Returns(CreatedUserId);

            UserRegistrationOutcome outcome = _useCase.RegisterUser(PaddedUsername, PaddedEmail, PaddedPasswordHash);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void RegisterUser_ValidPaddedInput_ReturnsSuccessErrorCode()
        {
            _userRepository.CreateUser(Arg.Any<UserAccount>(), ValidUsername).Returns(CreatedUserId);

            UserRegistrationOutcome outcome = _useCase.RegisterUser(PaddedUsername, PaddedEmail, PaddedPasswordHash);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeSuccess));
        }

        [Test]
        public void RegisterUser_ValidPaddedInput_SetsCreatedUserId()
        {
            _userRepository.CreateUser(Arg.Any<UserAccount>(), ValidUsername).Returns(CreatedUserId);

            UserRegistrationOutcome outcome = _useCase.RegisterUser(PaddedUsername, PaddedEmail, PaddedPasswordHash);

            Assert.That(outcome.CreatedUserId, Is.EqualTo(CreatedUserId));
        }

        [Test]
        public void RegisterUser_ValidPaddedInput_PersistsTrimmedAccountWithActiveStatus()
        {
            UserAccount persistedAccount = null;
            _userRepository.CreateUser(Arg.Do<UserAccount>(account => persistedAccount = account), ValidUsername)
                .Returns(CreatedUserId);

            _useCase.RegisterUser(PaddedUsername, PaddedEmail, PaddedPasswordHash);

            Assert.That(persistedAccount.Status, Is.EqualTo(ExpectedActiveStatus));
        }

        [Test]
        public void RegisterUser_ValidPaddedInput_PersistsClockUtcCreatedAtTimestamp()
        {
            UserAccount persistedAccount = null;
            _userRepository.CreateUser(Arg.Do<UserAccount>(account => persistedAccount = account), ValidUsername)
                .Returns(CreatedUserId);

            _useCase.RegisterUser(PaddedUsername, PaddedEmail, PaddedPasswordHash);

            Assert.That(persistedAccount.CreatedAt, Is.EqualTo(ReferenceUtc));
        }

        [Test]
        public void RegisterUser_RepositoryThrowsInvalidOperationException_ReturnsPersistenceFailureErrorCode()
        {
            _userRepository.When(repository => repository.CreateUser(Arg.Any<UserAccount>(), ValidUsername))
                .Throw<InvalidOperationException>();

            UserRegistrationOutcome outcome = _useCase.RegisterUser(ValidUsername, ValidEmail, ValidPasswordHash);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodePersistenceFailure));
        }

        [TestCase(ZeroUserId)]
        [TestCase(NegativeUserId)]
        public void DeactivateAccount_NonPositiveUserId_ReturnsValidationErrorCode(int invalidUserId)
        {
            int userId = invalidUserId;

            UserDeactivationOutcome outcome = _useCase.DeactivateAccount(userId);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeValidationFailed));
        }

        [Test]
        public void DeactivateAccount_NonPositiveUserId_DoesNotCallUserRepository()
        {
            bool hasCalledRepository = false;
            _userRepository.When(repository => repository.HasDeactivatedAccount(Arg.Any<int>()))
                .Do(_ => hasCalledRepository = true);

            _useCase.DeactivateAccount(ZeroUserId);

            Assert.That(hasCalledRepository, Is.False);
        }

        [Test]
        public void DeactivateAccount_AccountNotFound_ReturnsValidationErrorCode()
        {
            _userRepository.HasDeactivatedAccount(CreatedUserId).Returns(false);

            UserDeactivationOutcome outcome = _useCase.DeactivateAccount(CreatedUserId);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeValidationFailed));
        }

        [Test]
        public void DeactivateAccount_ActiveAccountFound_ReturnsSuccessOutcome()
        {
            _userRepository.HasDeactivatedAccount(CreatedUserId).Returns(true);

            UserDeactivationOutcome outcome = _useCase.DeactivateAccount(CreatedUserId);

            Assert.That(outcome.IsSuccess, Is.True);
        }

        [Test]
        public void DeactivateAccount_ActiveAccountFound_ReturnsSuccessErrorCode()
        {
            _userRepository.HasDeactivatedAccount(CreatedUserId).Returns(true);

            UserDeactivationOutcome outcome = _useCase.DeactivateAccount(CreatedUserId);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodeSuccess));
        }

        [Test]
        public void DeactivateAccount_RepositoryThrowsInvalidOperationException_ReturnsPersistenceFailureErrorCode()
        {
            _userRepository.When(repository => repository.HasDeactivatedAccount(CreatedUserId))
                .Throw<InvalidOperationException>();

            UserDeactivationOutcome outcome = _useCase.DeactivateAccount(CreatedUserId);

            Assert.That(outcome.ErrorCode, Is.EqualTo(ErrorCodePersistenceFailure));
        }
    }
}
