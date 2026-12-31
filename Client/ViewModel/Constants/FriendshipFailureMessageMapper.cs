using System.Collections.Generic;
using Model.Services;

namespace ViewModel.Constants
{
    /// <summary>
    /// Maps social operation failure reasons to dialog message codes.
    /// </summary>
    internal static class FriendshipFailureMessageMapper
    {
        private static readonly Dictionary<FriendshipFailureReason, int> FailureCodes =
            new Dictionary<FriendshipFailureReason, int>
            {
                { FriendshipFailureReason.UserNotFound, MessageCode.FriendUserNotFound },
                { FriendshipFailureReason.Duplicate, MessageCode.FriendRequestDuplicate },
                { FriendshipFailureReason.PlayerBlocked, MessageCode.FriendPlayerBlocked },
                { FriendshipFailureReason.InvalidState, MessageCode.FriendInvalidState },
                { FriendshipFailureReason.ValidationFailed, MessageCode.FriendValidationFailed },
                { FriendshipFailureReason.AccountSessionRequired, MessageCode.FriendSessionRequired }
            };

        /// <summary>Resolves the dialog message code for a rejected social operation.</summary>
        /// <param name="failureReason">The typed rejection reason returned by the social services.</param>
        /// <returns>The <see cref="MessageCode"/> matching the rejection reason.</returns>
        public static int ResolveFailureCode(FriendshipFailureReason failureReason)
        {
            return FailureCodes.TryGetValue(failureReason, out int messageCode)
                ? messageCode
                : MessageCode.UnexpectedError;
        }
    }
}
