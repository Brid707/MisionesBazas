using System;
using Model.IFriendShipService;

namespace Model.Services
{
    /// <summary>
    /// Carries an incoming lobby game invitation sent by a friend.
    /// </summary>
    public sealed class GameInvitationReceivedEventArgs : EventArgs
    {
        public GameInvitationReceivedEventArgs(GameInvitation invitation)
        {
            Invitation = invitation;
        }

        public GameInvitation Invitation { get; }
    }
}
