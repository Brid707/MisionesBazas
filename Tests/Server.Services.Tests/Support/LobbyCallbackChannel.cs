using System.ServiceModel;
using NSubstitute;
using Services.Contracts;

namespace Server.Services.Tests
{
    /// <summary>Creates lobby callbacks that also behave as WCF channels.</summary>
    internal static class LobbyCallbackChannel
    {
        internal static ILobbyCallback Create(CommunicationState channelState, string sessionId = null)
        {
            ILobbyCallback callback = Substitute.For<ILobbyCallback, IContextChannel>();
            var channel = (IContextChannel)callback;
            channel.State.Returns(channelState);
            channel.SessionId.Returns(sessionId);

            return callback;
        }
    }
}
