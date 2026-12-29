using System;
using NUnit.Framework;
using Services.Security;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsSessionTokenGenerator
    {
        private const int ExpectedTokenByteLength = 32;

        [Test]
        public void CreateToken_DecodedFromBase64_HasThirtyTwoBytes()
        {
            string token = SessionTokenGenerator.CreateToken();

            Assert.That(Convert.FromBase64String(token), Has.Length.EqualTo(ExpectedTokenByteLength));
        }

        [Test]
        public void CreateToken_ConsecutiveCalls_ReturnsDistinctTokens()
        {
            string firstToken = SessionTokenGenerator.CreateToken();

            string secondToken = SessionTokenGenerator.CreateToken();

            Assert.That(secondToken, Is.Not.EqualTo(firstToken));
        }
    }
}
