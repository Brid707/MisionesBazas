using System;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Security;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Account
{
    [TestFixture]
    public sealed class TestsUserLoginService
    {
        private const string Email = "pilot@example.com";
        private const string PasswordHash = "test-password-hash";
        private const string GuestToken = "guest-token";
        private const string ExpectedGuestUsername = "Guest_0015";
        private const int GuestUserId = -15;
        private IUserLoginUseCase _loginUseCase;
        private IGuestParticipantCredentialRegistry _guestCredentialRegistry;
        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _loginUseCase = Substitute.For<IUserLoginUseCase>();
            _loginUseCase.BuildGuestUsername(GuestUserId).Returns(ExpectedGuestUsername);
            _guestCredentialRegistry = Substitute.For<IGuestParticipantCredentialRegistry>();
            _guestCredentialRegistry.ResolveOrIssueCredential(Arg.Any<string>())
                .Returns(new GuestParticipantCredential(GuestUserId, GuestToken, default));
            _logger = Substitute.For<ILoggerService>();
        }

        [Test]
        public void Login_UserStorageFails_ReturnsStorageUnavailable()
        {
            string responseMessage = null;
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(_ => throw new UserAccountStorageException());
            UserLoginService service = CreateService((_, message, _) => responseMessage = message);

            service.Login(Email, PasswordHash);

            Assert.That(responseMessage, Is.EqualTo("ChatStorageUnavailable"));
        }

        [Test]
        public void Login_VerificationStorageFails_ReturnsStorageUnavailable()
        {
            string responseMessage = null;
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(_ => throw new AccountCredentialStorageException());
            UserLoginService service = CreateService((_, message, _) => responseMessage = message);

            service.Login(Email, PasswordHash);

            Assert.That(responseMessage, Is.EqualTo("ChatStorageUnavailable"));
        }

        [Test]
        public void Login_StorageFails_DoesNotReturnAuthenticatedUser()
        {
            bool? isAuthenticated = null;
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(_ => throw new UserAccountStorageException());
            UserLoginService service = CreateService((isSuccessful, _, _) => isAuthenticated = isSuccessful);

            service.Login(Email, PasswordHash);

            Assert.That(isAuthenticated, Is.False);
        }

        [Test]
        public void Login_ProgrammingFailure_IsNotReportedAsDatabaseFailure()
        {
            _loginUseCase.AuthenticateSession(Email, PasswordHash).Returns(_ => throw new InvalidOperationException());
            UserLoginService service = CreateService(IgnoreResponse);

            TestDelegate operation = () => service.Login(Email, PasswordHash);

            Assert.Throws<InvalidOperationException>(operation);
        }

        [Test]
        public void Login_CallbackDisconnects_DoesNotThrow()
        {
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(LoginAuthenticationOutcome.CreateInvalidCredentials());
            UserLoginService service = CreateService((_, _, _) => throw new CommunicationException());

            TestDelegate operation = () => service.Login(Email, PasswordHash);

            Assert.DoesNotThrow(operation);
        }

        [Test]
        public void Login_CallbackTimesOut_DoesNotThrow()
        {
            _loginUseCase.AuthenticateSession(Email, PasswordHash)
                .Returns(LoginAuthenticationOutcome.CreateInvalidCredentials());
            UserLoginService service = CreateService((_, _, _) => throw new TimeoutException());

            TestDelegate operation = () => service.Login(Email, PasswordHash);

            Assert.DoesNotThrow(operation);
        }

        [Test]
        public void StartGuestSession_IdentityIssued_ReturnsGuestIdentifier()
        {
            UserLoginService service = CreateService(IgnoreResponse);

            User guest = service.StartGuestSession();

            Assert.That(guest.IdUser, Is.EqualTo(GuestUserId));
        }

        [Test]
        public void StartGuestSession_IdentityIssued_ReturnsGuestToken()
        {
            UserLoginService service = CreateService(IgnoreResponse);

            User guest = service.StartGuestSession();

            Assert.That(guest.AccountSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public void StartGuestSession_IdentityIssued_ReturnsGuestUsername()
        {
            UserLoginService service = CreateService(IgnoreResponse);

            User guest = service.StartGuestSession();

            Assert.That(guest.Username, Is.EqualTo(ExpectedGuestUsername));
        }

        private UserLoginService CreateService(Action<bool, string, User> notifyLoginResult)
        {
            var dependencies = new UserLoginServiceDependencyContext
            {
                UserLoginUseCase = _loginUseCase,
                GuestCredentialRegistry = _guestCredentialRegistry
            };

            return new UserLoginService(dependencies, _logger, notifyLoginResult);
        }

        private static void IgnoreResponse(bool isSuccessful, string message, User user)
        {
        }
    }
}
