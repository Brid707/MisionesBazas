using System;
using Model.Services;
using NUnit.Framework;

namespace Client.Model.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsMatchClientException
    {
        private const string FailureMessage = "Match failed.";

        [Test]
        public void Constructor_WithoutArguments_ProvidesDetail()
        {
            var exception = new MatchClientException();

            Assert.That(exception.Detail, Is.Not.Null);
        }

        [Test]
        public void Constructor_WithMessage_CopiesMessageToDetail()
        {
            var exception = new MatchClientException(FailureMessage);

            Assert.That(exception.Detail.Message, Is.EqualTo(FailureMessage));
        }

        [Test]
        public void Constructor_WithInnerException_PreservesCause()
        {
            var cause = new TimeoutException();

            var exception = new MatchClientException(FailureMessage, cause);

            Assert.That(exception.InnerException, Is.SameAs(cause));
        }
    }
}
