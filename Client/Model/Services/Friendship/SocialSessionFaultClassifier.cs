using System;
using System.ServiceModel;

using Model.Security;
using FriendsFault = Model.IFriendShipService.FriendshipOperationResult;
using FriendsReason = Model.IFriendShipService.FriendshipFailureReason;
using RequestsFault = Model.IFriendsRequestService.FriendshipOperationResult;
using RequestsReason = Model.IFriendsRequestService.FriendshipFailureReason;

namespace Model.Services
{
    /// <summary>Recognizes only the social authorization contract and its exact legacy identifier.</summary>
    internal static class SocialSessionFaultClassifier
    {
        private const string LegacySessionRequiredIdentifier = "AccountSessionRequired";

        internal static bool TryHandleFault(FaultException fault)
        {
            bool isSessionRequired = false;
            if (fault is FaultException<FriendsFault> friendsFault)
            {
                isSessionRequired = IsSessionRequiredResult(friendsFault.Detail);
            }
            else if (fault is FaultException<RequestsFault> requestsFault)
            {
                isSessionRequired = IsSessionRequiredResult(requestsFault.Detail);
            }
            else if (fault.GetType() == typeof(FaultException))
            {
                isSessionRequired = string.Equals(fault.Message, LegacySessionRequiredIdentifier,
                    StringComparison.Ordinal);
            }
            if (isSessionRequired)
            {
                AccountSessionRequestScope.Current?.InvalidateSession();
            }
            return isSessionRequired;
        }

        internal static bool IsSessionRequiredResult(object result)
        {
            bool isSessionRequired = false;
            if (result is FriendsFault friendsResult)
            {
                isSessionRequired = !friendsResult.IsSuccess &&
                    friendsResult.FailureReason == FriendsReason.AccountSessionRequired;
            }
            else if (result is RequestsFault requestsResult)
            {
                isSessionRequired = !requestsResult.IsSuccess &&
                    requestsResult.FailureReason == RequestsReason.AccountSessionRequired;
            }
            return isSessionRequired;
        }
    }
}
