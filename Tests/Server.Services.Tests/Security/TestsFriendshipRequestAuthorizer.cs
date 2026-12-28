using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsFriendshipRequestAuthorizer
    {
        private const int RequesterUserId = 51;

        private IAccountAccessPolicy _accountAccessPolicy;
        private FriendshipRequestAuthorizer _authorizer;

        [SetUp]
        public void SetUp()
        {
            _accountAccessPolicy = Substitute.For<IAccountAccessPolicy>();
            _authorizer = new FriendshipRequestAuthorizer(_accountAccessPolicy, Substitute.For<ILoggerService>());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IsRequestAllowed_PolicyEvaluated_ReturnsPolicyDecision(bool isAllowedByPolicy)
        {
            _accountAccessPolicy.IsAccountOperationAllowed(RequesterUserId, Arg.Any<string>())
                .Returns(isAllowedByPolicy);

            Assert.That(_authorizer.IsRequestAllowed(RequesterUserId), Is.EqualTo(isAllowedByPolicy));
        }

        [Test]
        public void IsRequestAllowed_PolicyStorageFails_ReturnsFalse()
        {
            _accountAccessPolicy.IsAccountOperationAllowed(RequesterUserId, Arg.Any<string>())
                .Returns(_ => throw new ChatModerationPersistenceException());

            Assert.That(_authorizer.IsRequestAllowed(RequesterUserId), Is.False);
        }
    }
}
