using System.Collections.Generic;
using Services.DataContracts;
using AppFriendship = Application.Models.Friendship;

namespace Services.Mapping
{
    internal static class FriendshipFailureReasonMapper
    {
        private static readonly IReadOnlyDictionary<AppFriendship.FriendshipFailureReason, FriendshipFailureReason>
            ReasonsByApplication = new Dictionary<AppFriendship.FriendshipFailureReason, FriendshipFailureReason>
            {
                { AppFriendship.FriendshipFailureReason.None, FriendshipFailureReason.None },
                { AppFriendship.FriendshipFailureReason.ValidationFailed, FriendshipFailureReason.ValidationFailed },
                { AppFriendship.FriendshipFailureReason.UserNotFound, FriendshipFailureReason.UserNotFound },
                { AppFriendship.FriendshipFailureReason.Duplicate, FriendshipFailureReason.Duplicate },
                { AppFriendship.FriendshipFailureReason.PlayerBlocked, FriendshipFailureReason.PlayerBlocked },
                { AppFriendship.FriendshipFailureReason.InvalidState, FriendshipFailureReason.InvalidState },
                {
                    AppFriendship.FriendshipFailureReason.PersistenceFailure,
                    FriendshipFailureReason.PersistenceFailure
                }
            };

        internal static FriendshipFailureReason MapFailureReason(
            AppFriendship.FriendshipFailureReason applicationFailureReason)
        {
            return ContractEnumMapper.MapEnum(applicationFailureReason, ReasonsByApplication);
        }
    }
}
