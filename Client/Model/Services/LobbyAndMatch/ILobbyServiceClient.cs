using System.ServiceModel;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>Combines the lobby and match operations with the lifecycle of their duplex channel.</summary>
    public interface ILobbyServiceClient : ILobbyService, ICommunicationObject
    {
    }
}
