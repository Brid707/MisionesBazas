using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Services.Security;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsAuthenticatedAccountSessionRegistry
    {
        private const string SessionsFieldName = "_authenticatedAccountSessions";
        private const string ExpiresAtPropertyName = "AccountSessionExpiresAtUtc";
        private const string UnknownToken = "unknown-session-token";
        private const string EmptyToken = "";
        private const string PrimaryUsername = "PrimaryPlayer";
        private const string SecondaryUsername = "SecondaryPlayer";

        private const int PrimaryUserId = 101;
        private const int SecondaryUserId = 202;
        private const int UnresolvedUserId = 0;
        private const int ExpectedTokenByteLength = 32;
        private const int ExpiredMinutesOffset = -1;

        [Test]
        public void CreateAccountSession_ValidAccountUserId_ReturnsThirtyTwoByteBase64Token()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();

            string sessionToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);

            Assert.That(Convert.FromBase64String(sessionToken).Length, Is.EqualTo(ExpectedTokenByteLength));
        }

        [Test]
        public void CreateAccountSession_ConsecutiveCalls_ReturnsDistinctTokens()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();
            string firstToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);

            string secondToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);

            Assert.That(secondToken, Is.Not.EqualTo(firstToken));
        }

        [Test]
        public void ResolveAccountUserId_IssuedToken_ReturnsAssociatedUserId()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();
            string sessionToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);

            int resolvedUserId = registry.ResolveAccountUserId(sessionToken);

            Assert.That(resolvedUserId, Is.EqualTo(PrimaryUserId));
        }

        [Test]
        public void ResolveAccountUserId_NullToken_ReturnsZero()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();

            int resolvedUserId = registry.ResolveAccountUserId(null);

            Assert.That(resolvedUserId, Is.EqualTo(UnresolvedUserId));
        }

        [Test]
        public void ResolveAccountUserId_EmptyToken_ReturnsZero()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();

            int resolvedUserId = registry.ResolveAccountUserId(EmptyToken);

            Assert.That(resolvedUserId, Is.EqualTo(UnresolvedUserId));
        }

        [Test]
        public void ResolveAccountUserId_UnknownToken_ReturnsZero()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();

            int resolvedUserId = registry.ResolveAccountUserId(UnknownToken);

            Assert.That(resolvedUserId, Is.EqualTo(UnresolvedUserId));
        }

        [Test]
        public void RevokeAccountSessions_TargetUserWithMultipleTokens_RevokesOnlyTargetUserSessions()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();
            string firstPrimaryToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);
            string secondPrimaryToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);
            string secondaryToken = registry.CreateAccountSession(SecondaryUserId, SecondaryUsername);

            registry.RevokeAccountSessions(PrimaryUserId);

            Assert.That(registry.ResolveAccountUserId(firstPrimaryToken) == UnresolvedUserId &&
                registry.ResolveAccountUserId(secondPrimaryToken) == UnresolvedUserId &&
                registry.ResolveAccountUserId(secondaryToken) == SecondaryUserId, Is.True);
        }

        [Test]
        public void ResolveAccountUserId_ExpiredSessionToken_ReturnsZeroAndRemovesSession()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();
            string expiredToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);
            ExpireSession(registry, expiredToken);

            int resolvedUserId = registry.ResolveAccountUserId(expiredToken);

            Assert.That(resolvedUserId == UnresolvedUserId && !GetSessionDictionary(registry).Contains(expiredToken),
                Is.True);
        }

        [Test]
        public void CreateAccountSession_WithExistingExpiredSession_PurgesExpiredEntries()
        {
            AuthenticatedAccountSessionRegistry registry = new AuthenticatedAccountSessionRegistry();
            string expiredToken = registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);
            ExpireSession(registry, expiredToken);

            registry.CreateAccountSession(SecondaryUserId, SecondaryUsername);

            Assert.That(GetSessionDictionary(registry).Contains(expiredToken), Is.False);
        }

        [Test]
        public void FindActiveUsername_ActiveSession_ReturnsUsernameOfAccount()
        {
            var registry = new AuthenticatedAccountSessionRegistry();
            registry.CreateAccountSession(SecondaryUserId, SecondaryUsername);
            registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);

            string username = registry.FindActiveUsername(PrimaryUserId);

            Assert.That(username, Is.EqualTo(PrimaryUsername));
        }

        [Test]
        public void FindActiveUsername_ExpiredSession_ReturnsNull()
        {
            var registry = new AuthenticatedAccountSessionRegistry();
            ExpireSession(registry, registry.CreateAccountSession(PrimaryUserId, PrimaryUsername));

            string username = registry.FindActiveUsername(PrimaryUserId);

            Assert.That(username, Is.Null);
        }

        [Test]
        public void FindActiveUsername_RevokedSession_ReturnsNull()
        {
            var registry = new AuthenticatedAccountSessionRegistry();
            registry.CreateAccountSession(PrimaryUserId, PrimaryUsername);
            registry.RevokeAccountSessions(PrimaryUserId);

            string username = registry.FindActiveUsername(PrimaryUserId);

            Assert.That(username, Is.Null);
        }

        [Test]
        public void FindActiveUsername_AccountWithoutSession_ReturnsNull()
        {
            var registry = new AuthenticatedAccountSessionRegistry();

            string username = registry.FindActiveUsername(PrimaryUserId);

            Assert.That(username, Is.Null);
        }

        private static IDictionary GetSessionDictionary(AuthenticatedAccountSessionRegistry registry)
        {
            FieldInfo sessionsField = typeof(AuthenticatedAccountSessionRegistry).GetField(SessionsFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return (IDictionary)sessionsField.GetValue(registry);
        }

        private static void ExpireSession(AuthenticatedAccountSessionRegistry registry, string sessionToken)
        {
            IDictionary sessions = GetSessionDictionary(registry);
            object session = sessions[sessionToken];
            PropertyInfo expiresAtProperty = session.GetType().GetProperty(ExpiresAtPropertyName);
            expiresAtProperty.SetValue(session, DateTime.UtcNow.AddMinutes(ExpiredMinutesOffset));
        }
    }
}
