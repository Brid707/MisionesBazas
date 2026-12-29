using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.Contracts;
using Services.Services;

namespace Services.Security
{
    /// <summary>Requires the issued guest credential and both active callbacks in the same room.</summary>
    public sealed class GuestLobbyProfileAccess : IGuestLobbyProfileAccess
    {
        private readonly ILobbyCallbackRegistry _callbackRegistry;
        private readonly IGuestParticipantCredentialRegistry _guestCredentialRegistry;

        public GuestLobbyProfileAccess(ILobbyCallbackRegistry callbackRegistry,
            IGuestParticipantCredentialRegistry guestCredentialRegistry)
        {
            _callbackRegistry = callbackRegistry;
            _guestCredentialRegistry = guestCredentialRegistry;
        }

        public bool CanViewProfile(GuestLobbyProfileAccessRequest accessRequest)
        {
            int guestViewerUserId = _guestCredentialRegistry.ResolveGuestUserId(accessRequest.GuestSessionToken);
            bool isAllowed = guestViewerUserId != GuestParticipantCredential.UnresolvedGuestUserId;
            if (isAllowed)
            {
                KeyValuePair<int, ILobbyCallback>[] participants =
                    _callbackRegistry.GetRoomCallbacks(accessRequest.LobbyCode);
                isAllowed = IsParticipantConnected(participants, guestViewerUserId) &&
                    IsParticipantConnected(participants, accessRequest.ProfileOwnerUserId);
            }

            return isAllowed;
        }

        private static bool IsParticipantConnected(KeyValuePair<int, ILobbyCallback>[] participants,
            int participantUserId)
        {
            return participants.Where(participant => participant.Key == participantUserId)
                .Any(participant => IsChannelOpened(participant.Value));
        }

        private static bool IsChannelOpened(ILobbyCallback callback)
        {
            return (callback as ICommunicationObject)?.State == CommunicationState.Opened;
        }
    }
}
