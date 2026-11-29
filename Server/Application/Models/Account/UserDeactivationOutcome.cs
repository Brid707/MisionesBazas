namespace Application.Models
{
    /// <summary>
    /// Represents the outcome of a user account deactivation operation executed within the application core.
    /// </summary>
    public sealed class UserDeactivationOutcome
    {
        public bool IsSuccess { get; set; }

        public string Message { get; set; }

        public int ErrorCode { get; set; }
    }
}
