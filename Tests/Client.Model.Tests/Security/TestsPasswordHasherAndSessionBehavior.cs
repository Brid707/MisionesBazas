using System;
using System.ServiceModel.Channels;

using Model.Security;
using Model.Session;
using NUnit.Framework;

namespace Client.Model.Tests.Security
{
    [TestFixture]
    public sealed class TestsPasswordHasherAndSessionBehavior
    {
        private const string EmptyString = "";
        private const string StandardVectorInput = "abc";
        private const string StandardVectorUpperInput = "ABC";
        private const string EmptyStringExpectedSha256 =
            "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        private const string StandardVectorExpectedSha256 =
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

        private const string AccountSessionHeaderName = "AccountSessionToken";
        private const string AccountSessionHeaderNamespace = "urn:misiones-bazas:account-session";
        private const string TestAction = "urn:test:action";
        private const string SampleAccountToken = "account-session-token-value";
        private const string SampleGuestToken = "guest-session-token-value";

        private const int HeaderNotFoundIndex = -1;
        private const int RegisteredUserId = 101;
        private const int GuestUserId = -101;

        [TearDown]
        public void TearDown()
        {
            UserSession.Current.ClearSession();
        }

        [Test]
        public void ComputeSha256Hash_NullInput_ReturnsEmptyString()
        {
            string input = null;

            string hash = PasswordHasher.ComputeSha256Hash(input);

            Assert.That(hash, Is.EqualTo(EmptyString));
        }

        [Test]
        public void ComputeSha256Hash_EmptyString_ReturnsKnownEmptySha256()
        {
            string input = EmptyString;

            string hash = PasswordHasher.ComputeSha256Hash(input);

            Assert.That(hash, Is.EqualTo(EmptyStringExpectedSha256));
        }

        [Test]
        public void ComputeSha256Hash_KnownStandardVector_ReturnsLowercaseHexSha256()
        {
            string input = StandardVectorInput;

            string hash = PasswordHasher.ComputeSha256Hash(input);

            Assert.That(hash, Is.EqualTo(StandardVectorExpectedSha256));
        }

        [Test]
        public void ComputeSha256Hash_DifferentCasing_ProducesDistinctHashes()
        {
            string lowercaseHash = PasswordHasher.ComputeSha256Hash(StandardVectorInput);

            string uppercaseHash = PasswordHasher.ComputeSha256Hash(StandardVectorUpperInput);

            Assert.That(uppercaseHash, Is.Not.EqualTo(lowercaseHash));
        }

        [Test]
        public void ComputeSha256Hash_RepeatedCallsWithSameInput_ReturnsIdenticalHash()
        {
            string firstHash = PasswordHasher.ComputeSha256Hash(StandardVectorInput);

            string secondHash = PasswordHasher.ComputeSha256Hash(StandardVectorInput);

            Assert.That(secondHash, Is.EqualTo(firstHash));
        }

        [Test]
        public void BeforeSendRequest_SignedInAccountToken_AttachesAccountSessionHeader()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = RegisteredUserId,
                AccountSessionToken = SampleAccountToken
            });
            AccountSessionEndpointBehavior behavior = new AccountSessionEndpointBehavior();
            Message message = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, TestAction);

            object correlationState = behavior.BeforeSendRequest(ref message, null);

            string attachedToken = message.Headers.GetHeader<string>(AccountSessionHeaderName,
                AccountSessionHeaderNamespace);
            Assert.That(correlationState == null && attachedToken == SampleAccountToken, Is.True);
        }

        [Test]
        public void BeforeSendRequest_BothAccountAndGuestTokens_PrefersAccountSessionToken()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = RegisteredUserId,
                AccountSessionToken = SampleAccountToken,
                GuestSessionToken = SampleGuestToken
            });
            AccountSessionEndpointBehavior behavior = new AccountSessionEndpointBehavior();
            Message message = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, TestAction);

            behavior.BeforeSendRequest(ref message, null);

            string attachedToken = message.Headers.GetHeader<string>(AccountSessionHeaderName,
                AccountSessionHeaderNamespace);
            Assert.That(attachedToken, Is.EqualTo(SampleAccountToken));
        }

        [Test]
        public void BeforeSendRequest_OnlyGuestSessionToken_AttachesGuestSessionToken()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = GuestUserId,
                GuestSessionToken = SampleGuestToken
            });
            AccountSessionEndpointBehavior behavior = new AccountSessionEndpointBehavior();
            Message message = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, TestAction);

            behavior.BeforeSendRequest(ref message, null);

            string attachedToken = message.Headers.GetHeader<string>(AccountSessionHeaderName,
                AccountSessionHeaderNamespace);
            Assert.That(attachedToken, Is.EqualTo(SampleGuestToken));
        }

        [Test]
        public void BeforeSendRequest_UnauthenticatedSession_DoesNotAttachHeader()
        {
            UserSession.Current.ClearSession();
            AccountSessionEndpointBehavior behavior = new AccountSessionEndpointBehavior();
            Message message = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, TestAction);

            behavior.BeforeSendRequest(ref message, null);

            int headerIndex = message.Headers.FindHeader(AccountSessionHeaderName, AccountSessionHeaderNamespace);
            Assert.That(headerIndex, Is.EqualTo(HeaderNotFoundIndex));
        }

        [Test]
        public void AfterReceiveReply_DefaultInvocation_DoesNotThrow()
        {
            AccountSessionEndpointBehavior behavior = new AccountSessionEndpointBehavior();
            Message message = Message.CreateMessage(MessageVersion.Soap12WSAddressing10, TestAction);

            TestDelegate invokeHooks = () =>
            {
                behavior.AfterReceiveReply(ref message, null);
                behavior.AddBindingParameters(null, null);
                behavior.ApplyDispatchBehavior(null, null);
                behavior.Validate(null);
            };

            Assert.That(invokeHooks, Throws.Nothing);
        }
    }
}
