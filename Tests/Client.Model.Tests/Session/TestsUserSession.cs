using Model.GameServices;
using Model.Session;
using NUnit.Framework;

namespace Client.Model.Tests.Session
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsUserSession
    {
        private const string GuestToken = "guest-token";
        private const string RenewedGuestToken = "renewed-guest-token";
        private const int AccountUserId = 7;
        private const int GuestUserId = -15;

        [SetUp]
        public void SetUp()
        {
            UserSession.Current.ClearSession();
        }

        [TearDown]
        public void TearDown()
        {
            UserSession.Current.ClearSession();
        }

        [Test]
        public void EnsureActiveUserId_NoActiveUser_LeavesIdentifierUnassigned()
        {
            int userId = UserSession.Current.EnsureActiveUserId();

            Assert.That(userId, Is.Zero);
        }

        [Test]
        public void PreserveGuestIdentity_ServerAssignsIdentity_StoresIdentifier()
        {
            UserSession.Current.EnsureActiveUserId();

            UserSession.Current.PreserveGuestIdentity(CreateEntryDecision(GuestToken));

            Assert.That(UserSession.Current.CurrentUser.IdUser, Is.EqualTo(GuestUserId));
        }

        [TestCase(null)]
        [TestCase("")]
        public void PreserveGuestIdentity_TokenIsEmpty_KeepsPreviousToken(string emptyToken)
        {
            UserSession.Current.SetUser(new UserSessionData { GuestSessionToken = GuestToken });

            UserSession.Current.PreserveGuestIdentity(CreateEntryDecision(emptyToken));

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(GuestToken));
        }

        [Test]
        public void PreserveGuestIdentity_ServerReplacesIdentity_StoresNewToken()
        {
            UserSession.Current.SetUser(new UserSessionData { GuestSessionToken = GuestToken });

            UserSession.Current.PreserveGuestIdentity(CreateEntryDecision(RenewedGuestToken));

            Assert.That(UserSession.Current.CurrentUser.GuestSessionToken, Is.EqualTo(RenewedGuestToken));
        }

        [Test]
        public void PreserveGuestIdentity_AccountIsSignedIn_KeepsAccountIdentifier()
        {
            UserSession.Current.SetUser(new UserSessionData { IdUser = AccountUserId });

            UserSession.Current.PreserveGuestIdentity(CreateEntryDecision(GuestToken));

            Assert.That(UserSession.Current.CurrentUser.IdUser, Is.EqualTo(AccountUserId));
        }

        [Test]
        public void PreserveGuestIdentity_NoActiveUser_LeavesSessionEmpty()
        {
            UserSession.Current.PreserveGuestIdentity(CreateEntryDecision(GuestToken));

            Assert.That(UserSession.Current.CurrentUser, Is.Null);
        }

        private static LobbyResult CreateEntryDecision(string guestSessionToken)
        {
            return new LobbyResult { GuestUserId = GuestUserId, GuestSessionToken = guestSessionToken };
        }
    }
}
