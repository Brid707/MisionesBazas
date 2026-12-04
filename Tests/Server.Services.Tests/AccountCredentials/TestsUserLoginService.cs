using System;
using System.ServiceModel;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.DataContracts;
using Services.Services;
using Server.Services.Tests.Support;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.AccountCredentials
{
    [TestFixture]
    public sealed class TestsUserLoginService
    {
        private const string ValidEmail = "alice@example.com";
        private const string ValidPassword = "StrongPassword123!";
        private const string Username = "Alice";
        private const string AccountSessionToken = "session-token-99";
        private const string LoginSuccessMessage = "Login successful.";
        private const string InvalidCredentialsMessage = "Invalid email or password.";
        private const string EmailVerificationRequiredMessage = "EmailVerificationRequired";
        private const string ChatAccountBannedMessage = "ChatAccountBanned";
        private const string StorageUnavailableMessage = "ChatStorageUnavailable";
        private const string StorageFailureDetail = "Storage offline";

        private const int AuthenticatedUserId = 7;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int MessageArgIndex = 1;
        private const int UserArgIndex = 2;
        private const int TemporaryBanDays = 3;

        private IUserLoginUseCase _useCase;
        private ILoggerService _logger;
        private UserLoginService _service;

        [SetUp]
        public void SetUp()
        {
            _useCase = Substitute.For<IUserLoginUseCase>();
            _logger = Substitute.For<ILoggerService>();
            _service = new UserLoginService(_useCase, _logger);
        }

        [Test]
        public void Login_Succeeded_NotifiesCallbackWithMappedUser()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            bool isSuccess = false;
            string receivedMessage = null;
            User receivedUser = null;
            CaptureCallback(channel, (ok, msg, usr) =>
            {
                isSuccess = ok;
                receivedMessage = msg;
                receivedUser = usr;
            });
            _useCase.AuthenticateSession(ValidEmail, ValidPassword).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.Succeeded,
                AccountSessionToken = AccountSessionToken,
                User = new AuthenticatedUserData
                {
                    IdUser = AuthenticatedUserId,
                    Username = Username,
                    Email = ValidEmail
                }
            });

            InvokeLoginWithChannel(channel);
            bool matchesExpected = isSuccess &&
                receivedMessage == LoginSuccessMessage &&
                receivedUser != null &&
                receivedUser.IdUser == AuthenticatedUserId &&
                receivedUser.AccountSessionToken == AccountSessionToken;

            Assert.That(matchesExpected, Is.True);
        }

        [Test]
        public void Login_EmailVerificationRequired_NotifiesCallbackWithVerificationMessage()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            CaptureCallback(channel, (_, msg, __) => receivedMessage = msg);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.EmailVerificationRequired
            });

            InvokeLoginWithChannel(channel);

            Assert.That(receivedMessage, Is.EqualTo(EmailVerificationRequiredMessage));
        }

        [TestCase(true, ChatAccountBanType.Permanent)]
        [TestCase(false, ChatAccountBanType.Temporary)]
        public void Login_AccountBanned_NotifiesCallbackWithBanNotice(
            bool isPermanent, ChatAccountBanType expectedBanType)
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            User receivedUser = null;
            CaptureCallback(channel, (_, msg, usr) =>
            {
                receivedMessage = msg;
                receivedUser = usr;
            });
            DateTime evaluatedAt = DateTime.UtcNow;
            DateTime? endsAt = isPermanent ? (DateTime?)null : evaluatedAt.AddDays(TemporaryBanDays);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.AccountBanned,
                IsPermanentBan = isPermanent,
                EvaluatedAtUtc = evaluatedAt,
                BanEndsAtUtc = endsAt
            });

            InvokeLoginWithChannel(channel);
            bool matchesBan = receivedMessage == ChatAccountBannedMessage &&
                receivedUser?.ChatAccountBanNotice != null &&
                receivedUser.ChatAccountBanNotice.ChatAccountBanType == expectedBanType;

            Assert.That(matchesBan, Is.True);
        }

        [Test]
        public void Login_InvalidCredentials_NotifiesCallbackWithInvalidCredentialsMessage()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            CaptureCallback(channel, (_, msg, __) => receivedMessage = msg);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.InvalidCredentials
            });

            InvokeLoginWithChannel(channel);

            Assert.That(receivedMessage, Is.EqualTo(InvalidCredentialsMessage));
        }

        [Test]
        public void Login_AccountCredentialStorageException_NotifiesStorageUnavailable()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            CaptureCallback(channel, (_, msg, __) => receivedMessage = msg);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword)
                .Returns(_ => throw new AccountCredentialStorageException(StorageFailureDetail));

            InvokeLoginWithChannel(channel);

            Assert.That(receivedMessage, Is.EqualTo(StorageUnavailableMessage));
        }

        [Test]
        public void Login_ChatModerationPersistenceException_NotifiesStorageUnavailable()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            CaptureCallback(channel, (_, msg, __) => receivedMessage = msg);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword)
                .Returns(_ => throw new ChatModerationPersistenceException(
                    StorageFailureDetail, new InvalidOperationException(StorageFailureDetail)));

            InvokeLoginWithChannel(channel);

            Assert.That(receivedMessage, Is.EqualTo(StorageUnavailableMessage));
        }

        [Test]
        public void Login_InvalidOperationException_NotifiesStorageUnavailable()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            CaptureCallback(channel, (_, msg, __) => receivedMessage = msg);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword)
                .Returns(_ => throw new InvalidOperationException(StorageFailureDetail));

            InvokeLoginWithChannel(channel);

            Assert.That(receivedMessage, Is.EqualTo(StorageUnavailableMessage));
        }

        [Test]
        public void Login_TimeoutException_NotifiesStorageUnavailable()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            string receivedMessage = null;
            CaptureCallback(channel, (_, msg, __) => receivedMessage = msg);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword)
                .Returns(_ => throw new TimeoutException(StorageFailureDetail));

            InvokeLoginWithChannel(channel);

            Assert.That(receivedMessage, Is.EqualTo(StorageUnavailableMessage));
        }

        [Test]
        public void Login_CallbackThrowsCommunicationException_LogsWarning()
        {
            int warningCount = ZeroCount;
            _logger.When(logger => logger.Warning(Arg.Any<string>())).Do(_ => warningCount++);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.InvalidCredentials
            });
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            ((IUserLoginCallback)channel)
                .When(callback => callback.LoginResult(Arg.Any<bool>(), Arg.Any<string>(), Arg.Any<User>()))
                .Do(_ => throw new CommunicationException());

            InvokeLoginWithChannel(channel);

            Assert.That(warningCount, Is.EqualTo(SingleCount));
        }

        [Test]
        public void Login_CallbackThrowsTimeoutException_LogsWarning()
        {
            int warningCount = ZeroCount;
            _logger.When(logger => logger.Warning(Arg.Any<string>())).Do(_ => warningCount++);
            _useCase.AuthenticateSession(ValidEmail, ValidPassword).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.InvalidCredentials
            });
            IContextChannel channel = Substitute.For<IContextChannel, IUserLoginCallback>();
            ((IUserLoginCallback)channel)
                .When(callback => callback.LoginResult(Arg.Any<bool>(), Arg.Any<string>(), Arg.Any<User>()))
                .Do(_ => throw new TimeoutException());

            InvokeLoginWithChannel(channel);

            Assert.That(warningCount, Is.EqualTo(SingleCount));
        }

        private void InvokeLoginWithChannel(IContextChannel channel)
        {
            using (TestOperationContextScope.Create(channel))
            {
                _service.Login(ValidEmail, ValidPassword);
            }
        }

        private static void CaptureCallback(IContextChannel channel, Action<bool, string, User> handler)
        {
            ((IUserLoginCallback)channel)
                .When(callback => callback.LoginResult(Arg.Any<bool>(), Arg.Any<string>(), Arg.Any<User>()))
                .Do(callInfo => handler(
                    callInfo.ArgAt<bool>(ZeroCount),
                    callInfo.ArgAt<string>(MessageArgIndex),
                    callInfo.ArgAt<User>(UserArgIndex)));
        }
    }
}
