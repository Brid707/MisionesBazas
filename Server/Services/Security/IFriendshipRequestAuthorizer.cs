namespace Services.Security
{
    /// <summary>Confirms that a social request comes from the account it claims to act for.</summary>
    public interface IFriendshipRequestAuthorizer
    {
        /// <summary>
        /// Compares the session token of the current WCF request with the claimed account. Must be called before the
        /// first await of an operation because the token is read from the current operation context.
        /// </summary>
        bool IsRequestAllowed(int requesterUserId);
    }
}
