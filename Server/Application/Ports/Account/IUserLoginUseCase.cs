using Application.Models;

namespace Application.Ports
{
    /// <summary>
    /// Defines the primary driving port for user authentication and login operations.
    /// </summary>
    public interface IUserLoginUseCase
    {
        /// <summary>
        /// Authenticates a user given their email address and hashed password.
        /// </summary>
        /// <param name="email">The user's registered email address.</param>
        /// <param name="passwordHash">The SHA-256 hash of the password.</param>
        /// <returns>An <see cref="AuthenticatedUserData"/> object if credentials match; otherwise, null.</returns>
        AuthenticatedUserData AuthenticateUser(string email, string passwordHash);

        /// <summary>
        /// Authenticates credentials, verifies email and ban policies, and issues an account session when allowed.
        /// </summary>
        /// <param name="email">The user's registered email address.</param>
        /// <param name="passwordHash">The SHA-256 hash of the password.</param>
        /// <returns>
        /// A <see cref="LoginAuthenticationOutcome"/> describing access status and session or ban details.
        /// </returns>
        LoginAuthenticationOutcome AuthenticateSession(string email, string passwordHash);

        /// <summary>
        /// Verifies whether the provided credentials correspond to an authentic user.
        /// </summary>
        /// <param name="email">The user's email address.</param>
        /// <param name="passwordHash">The hashed password.</param>
        /// <returns>True only if credentials match and the email is verified; otherwise, false.</returns>
        bool IsLoginSuccessful(string email, string passwordHash);

        /// <summary>
        /// Builds the display name of a guest from the temporary identifier issued to it.
        /// </summary>
        /// <param name="guestUserId">The temporary guest identifier.</param>
        /// <returns>The same display name that the guest receives when entering a lobby.</returns>
        string BuildGuestUsername(int guestUserId);
    }
}
