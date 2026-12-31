using System.ServiceModel;
using Model.Security;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using FriendshipServiceClient = Model.IFriendShipService.FriendshipServiceClient;
using IFriendshipServiceCallback = Model.IFriendShipService.IFriendshipServiceCallback;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendshipServiceClientFactory
    {
        private FriendshipServiceClient _client;

        [SetUp]
        public void SetUp()
        {
            var factory = new FriendshipServiceClientFactory();
            _client = (FriendshipServiceClient)factory.CreateServiceClient(
                Substitute.For<IFriendshipServiceCallback>());
        }

        [TearDown]
        public void TearDown()
        {
            _client.Abort();
        }

        [Test]
        public void CreateServiceClient_ConfiguredEndpoint_TargetsFriendshipService()
        {
            EndpointAddress expectedAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.FriendshipServicePath);

            Assert.That(_client.Endpoint.Address, Is.EqualTo(expectedAddress));
        }

        [Test]
        public void CreateServiceClient_ConfiguredEndpoint_SendsAccountSession()
        {
            bool hasSessionBehavior =
                _client.Endpoint.EndpointBehaviors.Contains(typeof(AccountSessionEndpointBehavior));

            Assert.That(hasSessionBehavior, Is.True);
        }
    }
}
