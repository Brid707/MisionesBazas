using System.ServiceModel;
using Model.IFriendShipService;

namespace Model.Services
{
    /// <summary>Combines the social operations with the lifecycle of their duplex channel.</summary>
    public interface IFriendshipServiceClient : IFriendshipService, ICommunicationObject
    {
    }
}
