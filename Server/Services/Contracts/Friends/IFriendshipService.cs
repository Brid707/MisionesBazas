using System.Collections.Generic;
using System.ServiceModel;
using Services.DataContracts;
using Services.DataContracts.Friendship;

namespace Services.Contracts.Friendship
{
    /// <summary>
    /// Defines friend list, block, presence and game invitation operations for the account that owns the session.
    /// </summary>
    [ServiceContract(CallbackContract = typeof(IFriendshipServiceCallback))]
    public interface IFriendshipService
    {
        [OperationContract(IsOneWay = true)]
        void SubscribeSocialEvents(int userId);

        [OperationContract(IsOneWay = true)]
        void UnsubscribeSocialEvents(int userId);

        [OperationContract]
        [FaultContract(typeof(FriendshipOperationResult))]
        List<Friend> GetFriendsListByUserId(int userId);

        [OperationContract]
        FriendshipOperationResult BlockPlayer(int blockerUserId, int targetUserId);

        [OperationContract]
        FriendshipOperationResult UnblockPlayer(int blockerUserId, int targetUserId);

        [OperationContract]
        FriendshipOperationResult RemoveFriend(int userId, int friendUserId);

        [OperationContract(IsOneWay = true)]
        void SendGameInvitation(GameInvitation gameInvitation);
    }
}
