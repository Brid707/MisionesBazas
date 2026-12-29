using System;
using System.ServiceModel;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Security;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsGuestParticipantCredentialRegistry
    {
        private const string UnknownToken = "unknown-guest-token";
        private const string GuestCapacityReachedFault = "GuestCapacityReached";
        private const int ExpectedTokenByteLength = 32;
        private const int GuestSessionIdleLifetimeHours = 12;
        private const int PartialIdleHours = 7;
        private const int MaximumGuestSessions = 4096;

        private static readonly DateTime SessionStartUtc = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

        private ISystemClock _systemClock;
        private GuestParticipantCredentialRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _systemClock = Substitute.For<ISystemClock>();
            _systemClock.UtcNow.Returns(SessionStartUtc);
            _registry = new GuestParticipantCredentialRegistry(_systemClock);
        }

        [Test]
        public void ResolveOrIssueCredential_NoToken_IssuesThirtyTwoByteBase64Token()
        {
            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(null);

            Assert.That(Convert.FromBase64String(credential.Value), Has.Length.EqualTo(ExpectedTokenByteLength));
        }

        [Test]
        public void ResolveOrIssueCredential_NoToken_AssignsNegativeIdentifier()
        {
            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(null);

            Assert.That(credential.GuestUserId, Is.Negative);
        }

        [Test]
        public void ResolveOrIssueCredential_SecondGuestWithoutToken_AssignsDifferentIdentifier()
        {
            GuestParticipantCredential firstCredential = _registry.ResolveOrIssueCredential(null);

            GuestParticipantCredential secondCredential = _registry.ResolveOrIssueCredential(null);

            Assert.That(secondCredential.GuestUserId, Is.Not.EqualTo(firstCredential.GuestUserId));
        }

        [Test]
        public void ResolveOrIssueCredential_KnownToken_KeepsIdentity()
        {
            GuestParticipantCredential issuedCredential = _registry.ResolveOrIssueCredential(null);

            GuestParticipantCredential resolvedCredential = _registry.ResolveOrIssueCredential(issuedCredential.Value);

            Assert.That(resolvedCredential, Is.SameAs(issuedCredential));
        }

        [Test]
        public void ResolveOrIssueCredential_UnknownToken_DoesNotAdoptPresentedToken()
        {
            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(UnknownToken);

            Assert.That(credential.Value, Is.Not.EqualTo(UnknownToken));
        }

        [Test]
        public void ResolveOrIssueCredential_ExpiredToken_AssignsNewIdentifier()
        {
            GuestParticipantCredential expiredCredential = _registry.ResolveOrIssueCredential(null);
            SetElapsedHours(GuestSessionIdleLifetimeHours);

            GuestParticipantCredential newCredential = _registry.ResolveOrIssueCredential(expiredCredential.Value);

            Assert.That(newCredential.GuestUserId, Is.Not.EqualTo(expiredCredential.GuestUserId));
        }

        [Test]
        public void ResolveOrIssueCredential_CapacityReached_ThrowsGuestCapacityReachedFault()
        {
            FillRegistry();

            TestDelegate issueBeyondCapacity = () => _registry.ResolveOrIssueCredential(null);

            Assert.That(issueBeyondCapacity, Throws.TypeOf<FaultException<GuestSessionFault>>()
                .With.Property(nameof(FaultException<GuestSessionFault>.Detail))
                .Property(nameof(GuestSessionFault.FailureCode)).EqualTo(GuestCapacityReachedFault));
        }

        [Test]
        public void ResolveOrIssueCredential_CapacityHeldByExpiredGuests_IssuesCredential()
        {
            FillRegistry();
            SetElapsedHours(GuestSessionIdleLifetimeHours);

            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(null);

            Assert.That(credential, Is.Not.Null);
        }

        [Test]
        public void ResolveGuestUserId_KnownToken_ReturnsAssignedIdentifier()
        {
            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(null);

            int guestUserId = _registry.ResolveGuestUserId(credential.Value);

            Assert.That(guestUserId, Is.EqualTo(credential.GuestUserId));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(UnknownToken)]
        public void ResolveGuestUserId_TokenWithoutOwner_ReturnsZero(string presentedToken)
        {
            int guestUserId = _registry.ResolveGuestUserId(presentedToken);

            Assert.That(guestUserId, Is.Zero);
        }

        [Test]
        public void ResolveGuestUserId_ExpiredToken_ReturnsZero()
        {
            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(null);
            SetElapsedHours(GuestSessionIdleLifetimeHours);

            int guestUserId = _registry.ResolveGuestUserId(credential.Value);

            Assert.That(guestUserId, Is.Zero);
        }

        [Test]
        public void ResolveGuestUserId_TokenUsedBeforeExpiring_ExtendsSession()
        {
            GuestParticipantCredential credential = _registry.ResolveOrIssueCredential(null);
            SetElapsedHours(PartialIdleHours);
            _registry.ResolveGuestUserId(credential.Value);
            SetElapsedHours(PartialIdleHours + PartialIdleHours);

            int guestUserId = _registry.ResolveGuestUserId(credential.Value);

            Assert.That(guestUserId, Is.EqualTo(credential.GuestUserId));
        }

        private void SetElapsedHours(int elapsedHours)
        {
            _systemClock.UtcNow.Returns(SessionStartUtc.AddHours(elapsedHours));
        }

        private void FillRegistry()
        {
            for (int guestIndex = 0; guestIndex < MaximumGuestSessions; guestIndex++)
            {
                _registry.ResolveOrIssueCredential(null);
            }
        }
    }
}
