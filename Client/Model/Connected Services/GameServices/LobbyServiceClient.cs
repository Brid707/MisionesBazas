using Model.Services;

namespace Model.GameServices
{
    /// <summary>
    /// Exposes the WCF-generated proxy as a replaceable connection (Rule 6.1 justified partial extension), without
    /// modifying the auto-generated <c>Reference.cs</c>.
    /// </summary>
    public partial class LobbyServiceClient : ILobbyServiceClient
    {
    }
}
