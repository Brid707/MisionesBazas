using System.ServiceModel;
using Application.Models.Friendship;
using Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Builds the typed results shared by the social WCF services.</summary>
    internal static class FriendshipOperationResultMapper
    {
        private const string MessageAccountSessionRequired = "AccountSessionRequired";

        internal static FriendshipOperationResult MapToOperationResult(FriendshipActionOutcome friendshipActionOutcome)
        {
            return new FriendshipOperationResult
            {
                IsSuccess = friendshipActionOutcome.IsSuccess,
                FailureReason = FriendshipFailureReasonMapper.MapFailureReason(friendshipActionOutcome.FailureReason)
            };
        }

        internal static FriendshipOperationResult CreateSessionRequiredResult()
        {
            return CreateRejection(DataContracts.FriendshipFailureReason.AccountSessionRequired);
        }

        internal static FriendshipOperationResult CreateInvalidParametersResult()
        {
            return CreateRejection(DataContracts.FriendshipFailureReason.ValidationFailed);
        }

        /// <summary>Creates the fault for queries, whose contracts have no result code to report a rejection.</summary>
        internal static FaultException CreateSessionRequiredFault()
        {
            return new FaultException(MessageAccountSessionRequired);
        }

        private static FriendshipOperationResult CreateRejection(DataContracts.FriendshipFailureReason failureReason)
        {
            return new FriendshipOperationResult
            {
                IsSuccess = false,
                FailureReason = failureReason
            };
        }
    }
}
