namespace Model.Services
{
    /// <summary>
    /// Encapsulates the result of an account registration attempt returned to the client model.
    /// </summary>
    public sealed class AccountRegistrationResult
    {
        public bool IsSuccess { get; set; }

        public int ErrorCode { get; set; }

        public string Message { get; set; }
    }
}
