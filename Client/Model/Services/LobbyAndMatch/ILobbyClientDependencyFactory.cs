using System;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>Creates the collaborators that a lobby client binds to its own channel and events.</summary>
    public interface ILobbyClientDependencyFactory
    {
        /// <summary>Creates a configured duplex proxy that delivers server notices to the callback.</summary>
        ILobbyServiceClient CreateServiceClient(ILobbyServiceCallback callback);

        /// <summary>Creates the match client that shares the lobby channel.</summary>
        ILobbyMatchClient CreateMatchClient(Func<ILobbyServiceClient> clientAccessor, Action ensureClientIsOpen);

        /// <summary>Creates the handler that reports transport faults to the notifier.</summary>
        IWcfFaultHandler CreateFaultHandler(Action<AuthenticationErrorType> connectionErrorNotifier);
    }
}
