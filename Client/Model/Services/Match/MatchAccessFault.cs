namespace Model.Services
{
    /// <summary>Contains the reason for denying access to a match operation.</summary>
    public sealed class MatchAccessFault
    {
        public MatchAccessFailureReason FailureReason { get; set; }
    }
}
