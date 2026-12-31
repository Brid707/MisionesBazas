using Model.Services;
using NUnit.Framework;
using ChatAccountBanNoticeContract = Model.GameServices.ChatAccountBanNotice;
using UserContract = Model.GameServices.User;

namespace Client.Model.Tests.Authentication
{
    [TestFixture]
    public sealed class TestsUserContractMapper
    {
        private const int UserId = 7;
        private const string Username = "captain_one";
        private const string Email = "pilot@example.com";
        private const string SessionToken = "session-token";

        [Test]
        public void MapUser_MissingUser_ReturnsNull()
        {
            User user = UserContractMapper.MapUser(null);

            Assert.That(user, Is.Null);
        }

        [Test]
        public void MapUser_AuthenticatedUser_PreservesData()
        {
            var contract = new UserContract
            {
                IdUser = UserId,
                Username = Username,
                Email = Email,
                AccountSessionToken = SessionToken
            };

            User user = UserContractMapper.MapUser(contract);

            Assert.That(new object[] { user.IdUser, user.Username, user.Email, user.AccountSessionToken },
                Is.EqualTo(new object[] { UserId, Username, Email, SessionToken }));
        }

        [Test]
        public void MapUser_BannedAccount_IncludesBanNotice()
        {
            var contract = new UserContract { ChatAccountBanNotice = new ChatAccountBanNoticeContract() };

            User user = UserContractMapper.MapUser(contract);

            Assert.That(user.ChatAccountBanNotice, Is.Not.Null);
        }
    }
}
