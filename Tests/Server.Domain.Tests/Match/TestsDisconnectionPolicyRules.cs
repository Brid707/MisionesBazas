using System;
using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsDisconnectionPolicyRules
    {
        [TestCase(59, false)]
        [TestCase(60, true)]
        [TestCase(61, true)]
        public void HasGracePeriodExpired_ElapsedSeconds_HasExactBoundary(int elapsedSeconds, bool shouldHaveExpired)
        {
            var disconnectedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            bool hasExpired = DisconnectionPolicyRules.HasGracePeriodExpired(disconnectedAt,
                disconnectedAt.AddSeconds(elapsedSeconds));

            Assert.That(hasExpired, Is.EqualTo(shouldHaveExpired));
        }
    }
}
