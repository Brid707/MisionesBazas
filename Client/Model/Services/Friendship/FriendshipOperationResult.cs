namespace Model.Services
{
    /// <summary>Reports whether a social operation succeeded and why it was rejected.</summary>
    public sealed class FriendshipOperationResult
    {
        public bool IsSuccess { get; set; }

        public FriendshipFailureReason FailureReason { get; set; }
    }
}
