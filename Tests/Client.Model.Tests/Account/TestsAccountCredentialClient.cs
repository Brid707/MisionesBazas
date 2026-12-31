using System;
using Model.AccountCredentialService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using AccountCredentialSubmission = Model.Services.AccountCredentialSubmission;
using AccountCredentialSubmissionContract = Model.AccountCredentialService.AccountCredentialSubmission;

namespace Client.Model.Tests.Account
{
    [TestFixture]
    public sealed class TestsAccountCredentialClient
    {
        private const string Email = "captain@example.com";
        private const string Username = "captain_one";
        private const string CurrentPassword = "fixture-current";
        private const string NewPassword = "fixture-new";
        private const string EmailCultureName = "es-MX";
        private const string VerificationCode = "123456";
        private const string ResetAuthorizationToken = "fixture-reset";
        private const string AccountSessionToken = "fixture-session";

        private static readonly Guid ChallengeId = new Guid("8d2f3c1a-5b7e-4a60-9c1d-2e3f4a5b6c7d");

        [Test]
        public void ExecuteSubmittedRequest_CompleteSubmission_SendsEveryField()
        {
            AccountCredentialSubmissionContract sentContract = null;
            IAccountCredentialService service = Substitute.For<IAccountCredentialService>();
            service.ResetPassword(Arg.Do<AccountCredentialSubmissionContract>(contract => sentContract = contract))
                .Returns(new AccountCredentialNotice());
            var client = new AccountCredentialClient(Substitute.For<ILoggerService>());

            client.ExecuteSubmittedRequest(service, AccountCredentialOperation.ResetPassword, CreateSubmission());

            Assert.That(new object[] { sentContract.Email, sentContract.Username, sentContract.CurrentPassword,
                sentContract.NewPassword, sentContract.EmailCultureName, sentContract.ChallengeId,
                sentContract.VerificationCode, sentContract.PasswordResetAuthorizationToken,
                sentContract.AccountSessionToken }, Is.EqualTo(new object[] { Email, Username, CurrentPassword,
                NewPassword, EmailCultureName, ChallengeId, VerificationCode, ResetAuthorizationToken,
                AccountSessionToken }));
        }

        private static AccountCredentialSubmission CreateSubmission()
        {
            return new AccountCredentialSubmission
            {
                Email = Email,
                Username = Username,
                CurrentPassword = CurrentPassword,
                NewPassword = NewPassword,
                EmailCultureName = EmailCultureName,
                ChallengeId = ChallengeId,
                VerificationCode = VerificationCode,
                PasswordResetAuthorizationToken = ResetAuthorizationToken,
                AccountSessionToken = AccountSessionToken
            };
        }
    }
}
