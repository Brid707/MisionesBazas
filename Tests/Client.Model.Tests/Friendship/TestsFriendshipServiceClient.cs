using System.ServiceModel;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using FriendshipServiceClient = Model.IFriendShipService.FriendshipServiceClient;
using IFriendshipServiceCallback = Model.IFriendShipService.IFriendshipServiceCallback;

namespace Client.Model.Tests.Friendship
{
    [TestFixture]
    public sealed class TestsFriendshipServiceClient
    {
        private const string UnusedEndpointAddress = "net.tcp://localhost:1/FriendshipService";

        [Test]
        public void Closed_GeneratedClientIsAborted_NotifiesSubscriber()
        {
            bool hasNotified = false;
            var callbackContext = new InstanceContext(Substitute.For<IFriendshipServiceCallback>());
            IFriendshipServiceClient client = new FriendshipServiceClient(callbackContext, new NetTcpBinding(),
                new EndpointAddress(UnusedEndpointAddress));
            client.Closed += (_, _) => hasNotified = true;

            client.Abort();

            Assert.That(hasNotified, Is.True);
        }
    }
}
