namespace Application.Ports
{
    /// <summary>Creates unpredictable account tokens and protects short-code digests with a server-only
    /// secret.</summary>
    public interface IAccountCredentialCryptography
    {
        string GenerateVerificationCode();

        string GenerateAuthorizationToken();

        byte[] ComputeDigest(string value);

        string ComputePasswordHash(string password);
    }
}
