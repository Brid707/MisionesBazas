using System;
using Model.Services;

namespace Model.Session
{
    /// <summary>
    /// Abstraction of the active client-side social session, its friendship channels and account availability.
    /// </summary>
    public interface IFriendshipSession : IAccountAvailability
    {
        event EventHandler FriendsListChanged;

        IFriendshipClient Client { get; }

        IFriendsRequestClient RequestClient { get; }

        void NotifyFriendsListChanged();

        void ClearSession();
    }
}
