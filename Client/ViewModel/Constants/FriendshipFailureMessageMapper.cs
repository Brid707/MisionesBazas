using System.Collections.Generic;
using FriendContract = Model.IFriendShipService;
using RequestContract = Model.IFriendsRequestService;

namespace ViewModel.Constants
{
    /// <summary>
    /// Maps friendship operation failure reasons from both WCF social contracts to dialog message codes.
    /// </summary>
    internal static class FriendshipFailureMessageMapper
    {
        private static readonly Dictionary<RequestContract.FriendshipFailureReason, int> RequestFailureCodes =
            new Dictionary<RequestContract.FriendshipFailureReason, int>
            {
                { RequestContract.FriendshipFailureReason.UserNotFound, MessageCode.FriendUserNotFound },
                { RequestContract.FriendshipFailureReason.Duplicate, MessageCode.FriendRequestDuplicate },
                { RequestContract.FriendshipFailureReason.PlayerBlocked, MessageCode.FriendPlayerBlocked },
                { RequestContract.FriendshipFailureReason.InvalidState, MessageCode.FriendInvalidState },
                { RequestContract.FriendshipFailureReason.ValidationFailed, MessageCode.FriendValidationFailed },
                { RequestContract.FriendshipFailureReason.AccountSessionRequired, MessageCode.FriendSessionRequired }
            };

        private static readonly Dictionary<FriendContract.FriendshipFailureReason, int> SocialFailureCodes =
            new Dictionary<FriendContract.FriendshipFailureReason, int>
            {
                { FriendContract.FriendshipFailureReason.UserNotFound, MessageCode.FriendUserNotFound },
                { FriendContract.FriendshipFailureReason.Duplicate, MessageCode.FriendRequestDuplicate },
                { FriendContract.FriendshipFailureReason.PlayerBlocked, MessageCode.FriendPlayerBlocked },
                { FriendContract.FriendshipFailureReason.InvalidState, MessageCode.FriendInvalidState },
                { FriendContract.FriendshipFailureReason.ValidationFailed, MessageCode.FriendValidationFailed },
                { FriendContract.FriendshipFailureReason.AccountSessionRequired, MessageCode.FriendSessionRequired }
            };

        /// <summary>Resolves the dialog message code for a friend request operation rejection.</summary>
        /// <param name="failureReason">The typed rejection reason returned by the friend request service.</param>
        /// <returns>The <see cref="MessageCode"/> matching the rejection reason.</returns>
        public static int ResolveRequestFailureCode(RequestContract.FriendshipFailureReason failureReason)
        {
            return RequestFailureCodes.TryGetValue(failureReason, out int messageCode)
                ? messageCode
                : MessageCode.UnexpectedError;
        }

        /// <summary>Resolves the dialog message code for a friendship operation rejection.</summary>
        /// <param name="failureReason">The typed rejection reason returned by the friendship service.</param>
        /// <returns>The <see cref="MessageCode"/> matching the rejection reason.</returns>
        public static int ResolveSocialFailureCode(FriendContract.FriendshipFailureReason failureReason)
        {
            return SocialFailureCodes.TryGetValue(failureReason, out int messageCode)
                ? messageCode
                : MessageCode.UnexpectedError;
        }
    }
}
