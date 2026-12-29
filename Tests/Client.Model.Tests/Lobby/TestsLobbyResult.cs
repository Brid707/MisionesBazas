using System.IO;
using System.Runtime.Serialization;
using System.Text;
using Model.GameServices;
using NUnit.Framework;

namespace Client.Model.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyResult
    {
        private const int GuestUserId = -15;
        private const string ServerResponseTemplate =
            "<LobbyResult xmlns=\"http://schemas.datacontract.org/2004/07/Services.DataContracts\">" +
            "<GuestUserId>{0}</GuestUserId></LobbyResult>";

        [Test]
        public void GuestUserId_ServerResponse_ReadsAssignedIdentifier()
        {
            string serverResponse = string.Format(ServerResponseTemplate, GuestUserId);

            LobbyResult entryDecision = DeserializeEntryDecision(serverResponse);

            Assert.That(entryDecision.GuestUserId, Is.EqualTo(GuestUserId));
        }

        private static LobbyResult DeserializeEntryDecision(string serverResponse)
        {
            var serializer = new DataContractSerializer(typeof(LobbyResult));
            using (var responseStream = new MemoryStream(Encoding.UTF8.GetBytes(serverResponse)))
            {
                return (LobbyResult)serializer.ReadObject(responseStream);
            }
        }
    }
}
