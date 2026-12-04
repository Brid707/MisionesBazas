namespace Model.Services
{
    /// <summary>
    /// Specifies the categorization of communication or connection errors encountered during authentication.
    /// </summary>
    public enum AuthenticationErrorType
    {
        /// <summary>
        /// Indicates that the remote server endpoint could not be found or reached.
        /// </summary>
        ConnectionFailed,

        /// <summary>
        /// Indicates that the authentication request timed out waiting for a server response.
        /// </summary>
        Timeout,

        /// <summary>
        /// Indicates that a general communication fault occurred while contacting the server.
        /// </summary>
        CommunicationError,

        /// <summary>
        /// Indicates that the client endpoint or binding configuration is invalid.
        /// </summary>
        ClientConfigurationInvalid
    }
}
