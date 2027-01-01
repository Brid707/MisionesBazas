using Application.Ports;
using Application.UseCases;

namespace Application.Models.Friendship
{
    /// <summary>Groups the ports and the last data read that friendship workflows use.</summary>
    public sealed class FriendshipDependencyContext
    {
        public IFriendshipRepository FriendshipRepository { get; init; }

        public IUserRepository UserRepository { get; init; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; init; }
    }
}
