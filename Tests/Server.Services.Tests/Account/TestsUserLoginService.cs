using System;
using System.ServiceModel;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Account
{
    [TestFixture]
    public sealed class TestsUserLoginService
    {
        private const string Email = "pilot@example.com";
        private const string PasswordHash = "test-password-hash";
        private IUserLoginUseCase _loginUseCase;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _loginUseCase = Substitute.For<IUserLoginUseCase>();
            _logger = Substitute.For<ILoggerService>();
        }

        [Test]
        public void Login_UserStorageFails_ReturnsStorageUnavailable()
        {
            string responseMessage = null;
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(callInfo => throw new UserAccountStorageException());
            var service = new UserLoginService(_loginUseCase, _logger,
                (isSuccessful, message, user) => responseMessage = message);

            service.Login(Email, PasswordHash);

            Assert.That(responseMessage, Is.EqualTo("ChatStorageUnavailable"));
        }

        [Test]
        public void Login_VerificationStorageFails_ReturnsStorageUnavailable()
        {
            string responseMessage = null;
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(callInfo => throw new AccountCredentialStorageException());
            var service = new UserLoginService(_loginUseCase, _logger,
                (isSuccessful, message, user) => responseMessage = message);

            service.Login(Email, PasswordHash);

            Assert.That(responseMessage, Is.EqualTo("ChatStorageUnavailable"));
        }

        [Test]
        public void Login_StorageFails_DoesNotReturnAuthenticatedUser()
        {
            bool? isAuthenticated = null;
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(callInfo => throw new UserAccountStorageException());
            var service = new UserLoginService(_loginUseCase, _logger,
                (isSuccessful, message, user) => isAuthenticated = isSuccessful);

            service.Login(Email, PasswordHash);

            Assert.That(isAuthenticated, Is.False);
        }

        [Test]
        public void Login_ProgrammingFailure_IsNotReportedAsDatabaseFailure()
        {
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(callInfo => throw new InvalidOperationException());
            var service = new UserLoginService(_loginUseCase, _logger, IgnoreResponse);

            TestDelegate operation = () => service.Login(Email, PasswordHash);

            Assert.Throws<InvalidOperationException>(operation);
        }

        [Test]
        public void Login_CallbackDisconnects_DoesNotThrow()
        {
            _loginUseCase.AuthenticateSession(Email, PasswordHash).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.InvalidCredentials
            });
            var service = new UserLoginService(_loginUseCase, _logger,
                (isSuccessful, message, user) => throw new CommunicationException());

            TestDelegate operation = () => service.Login(Email, PasswordHash);

            Assert.DoesNotThrow(operation);
        }

        [Test]
        public void Login_CallbackTimesOut_DoesNotThrow()
        {
            _loginUseCase.AuthenticateSession(Email, PasswordHash).Returns(new LoginAuthenticationOutcome
            {
                Status = LoginAuthenticationStatus.InvalidCredentials
            });
            var service = new UserLoginService(_loginUseCase, _logger,
                (isSuccessful, message, user) => throw new TimeoutException());

            TestDelegate operation = () => service.Login(Email, PasswordHash);

            Assert.DoesNotThrow(operation);
        }

        private static void IgnoreResponse(bool isSuccessful, string message, User user)
        {
        }
    }
}
