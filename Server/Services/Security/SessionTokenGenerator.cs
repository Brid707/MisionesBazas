using System;
using System.Security.Cryptography;

namespace Services.Security
{
    /// <summary>Creates the unpredictable opaque tokens that identify account and guest sessions.</summary>
    internal static class SessionTokenGenerator
    {
        private const int TokenByteLength = 32;

        public static string CreateToken()
        {
            var tokenBytes = new byte[TokenByteLength];
            using (RandomNumberGenerator randomGenerator = RandomNumberGenerator.Create())
            {
                randomGenerator.GetBytes(tokenBytes);
            }

            return Convert.ToBase64String(tokenBytes);
        }
    }
}
