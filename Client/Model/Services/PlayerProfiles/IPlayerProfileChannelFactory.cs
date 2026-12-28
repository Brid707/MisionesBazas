using System.ServiceModel;
using Model.PlayerProfileService;

namespace Model.Services
{
    /// <summary>Provides the protected channel factory used by each player profile request.</summary>
    public interface IPlayerProfileChannelFactory
    {
        /// <summary>Creates a channel factory that the caller must close.</summary>
        ChannelFactory<IPlayerProfileService> CreateChannelFactory();
    }
}
