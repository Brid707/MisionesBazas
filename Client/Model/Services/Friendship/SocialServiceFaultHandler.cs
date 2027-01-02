using System;
using System.ServiceModel;
using FriendsFault = Model.IFriendShipService.FriendshipOperationResult;
using FriendsReason = Model.IFriendShipService.FriendshipFailureReason;
using RequestsFault = Model.IFriendsRequestService.FriendshipOperationResult;
using RequestsReason = Model.IFriendsRequestService.FriendshipFailureReason;

namespace Model.Services
{
    /// <summary>Translates social service faults while delegating account revocation to its existing policy.</summary>
    internal static class SocialServiceFaultHandler
    {
        private const string StorageUnavailableMessage = "Social query storage is unavailable.";
        private const string LegacyRequestsUnavailableIdentifier = "FriendRequestsUnavailable";

        /// <summary>Translates storage faults and delegates the remaining social authorization faults.</summary>
        /// <param name="fault">The declared WCF failure returned by the social service.</param>
        /// <returns>Whether the existing session policy recognized the remaining failure.</returns>
        /// <exception cref="SocialQueryUnavailableException">The social query could not access storage.</exception>
        internal static bool TryHandleFault(FaultException fault)
        {
            if (IsStorageUnavailable(fault))
            {
                throw new SocialQueryUnavailableException(StorageUnavailableMessage, fault);
            }
            return SocialSessionFaultClassifier.TryHandleFault(fault);
        }

        private static bool IsStorageUnavailable(FaultException fault)
        {
            bool isStorageUnavailable = false;
            if (fault is FaultException<FriendsFault> friendsFault)
            {
                isStorageUnavailable = friendsFault.Detail != null && !friendsFault.Detail.IsSuccess &&
                    friendsFault.Detail.FailureReason == FriendsReason.PersistenceFailure;
            }
            else if (fault is FaultException<RequestsFault> requestsFault)
            {
                isStorageUnavailable = requestsFault.Detail != null && !requestsFault.Detail.IsSuccess &&
                    requestsFault.Detail.FailureReason == RequestsReason.PersistenceFailure;
            }
            else if (fault.GetType() == typeof(FaultException))
            {
                isStorageUnavailable = string.Equals(fault.Message, LegacyRequestsUnavailableIdentifier,
                    StringComparison.Ordinal);
            }
            return isStorageUnavailable;
        }
    }
}
