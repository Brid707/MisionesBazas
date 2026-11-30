namespace Model.Services
{
    /// <summary>Classifies local adapter failures; never serialized or sent to the server.</summary>
    internal enum AccountCredentialClientFailure
    {
        Connection,
        Timeout,
        Configuration,
        Security
    }
}
