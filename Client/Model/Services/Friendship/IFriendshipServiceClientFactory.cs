using Model.IFriendShipService;

namespace Model.Services
{
    /// <summary>Creates the duplex proxies that a friendship client replaces after a disconnection.</summary>
    public interface IFriendshipServiceClientFactory
    {
        /// <summary>Creates a configured duplex proxy that delivers server notices to the callback.</summary>
        IFriendshipServiceClient CreateServiceClient(IFriendshipServiceCallback callback);
    }
}
