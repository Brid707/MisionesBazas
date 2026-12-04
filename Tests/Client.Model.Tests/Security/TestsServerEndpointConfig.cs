using System.ServiceModel;
using Model.Services;
using NUnit.Framework;

namespace Client.Model.Tests.Security
{
    [TestFixture]
    public sealed class TestsServerEndpointConfig
    {
        [Test]
        public void BuildEndpointAddress_LobbyServicePath_AttachesExpectedDnsIdentity()
        {
            EndpointIdentity expected = EndpointIdentity.CreateDnsIdentity(
                ServerEndpointConfig.ServerTlsCertificateDnsName);

            EndpointAddress address = ServerEndpointConfig.BuildEndpointAddress(ServerEndpointConfig.LobbyServicePath);

            Assert.That(address.Identity, Is.EqualTo(expected));
        }
    }
}
