using System.Collections.Generic;
using Services.Contracts;

namespace Services.Services
{
    /// <summary>Reads the callbacks registered by the participants of a room.</summary>
    public interface ILobbyCallbackRegistry
    {
        KeyValuePair<int, ILobbyCallback>[] GetRoomCallbacks(string lobbyCode);
    }
}
