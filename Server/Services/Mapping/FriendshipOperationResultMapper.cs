using System.ServiceModel;
using Application.Models.Friendship;
using Services.DataContracts;

namespace Services.Mapping
{
    /// <summary>Builds the results shared by the social WCF services.</summary>
    internal static class FriendshipOperationResultMapper
    {
        private const int ErrorCodeValidationFailed = 101;
        private const int ErrorCodeAccountSessionRequired = 1025;
        private const string MessageInvalidParameters = "Invalid user parameters.";
        private const string MessageAccountSessionRequired = "AccountSessionRequired";

        internal static OperationResult MapToOperationResult(FriendshipActionOutcome friendshipActionOutcome)
        {
            return new OperationResult
            {
                IsSuccess = friendshipActionOutcome.IsSuccess,
                ErrorCode = friendshipActionOutcome.ErrorCode,
                Message = friendshipActionOutcome.Message
            };
        }

        internal static OperationResult CreateSessionRequiredResult()
        {
            return CreateRejection(ErrorCodeAccountSessionRequired, MessageAccountSessionRequired);
        }

        internal static OperationResult CreateInvalidParametersResult()
        {
            return CreateRejection(ErrorCodeValidationFailed, MessageInvalidParameters);
        }

        /// <summary>Creates the fault for queries, whose contracts have no result code to report a rejection.</summary>
        internal static FaultException CreateSessionRequiredFault()
        {
            return new FaultException(MessageAccountSessionRequired);
        }

        private static OperationResult CreateRejection(int errorCode, string message)
        {
            return new OperationResult
            {
                IsSuccess = false,
                ErrorCode = errorCode,
                Message = message
            };
        }
    }
}
