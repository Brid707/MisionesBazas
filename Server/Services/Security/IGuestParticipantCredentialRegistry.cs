using System.ServiceModel;
using Services.DataContracts;

namespace Services.Security
{
    /// <summary>
    /// Issues guest identities and resolves them from their opaque token; an identifier sent by a client is never
    /// used to create or recover a guest.
    /// </summary>
    public interface IGuestParticipantCredentialRegistry
    {
        /// <summary>
        /// Recovers the guest that owns the token, or issues a new identity when nobody owns it. Recovering a guest
        /// counts as a use and extends the session.
        /// </summary>
        /// <param name="presentedToken">Token sent by the client; it may be missing, unknown or expired.</param>
        /// <returns>The credential of the recovered or newly issued guest.</returns>
        /// <exception cref="FaultException{GuestSessionFault}">
        /// Thrown when no more guest identities can be issued.
        /// </exception>
        GuestParticipantCredential ResolveOrIssueCredential(string presentedToken);

        /// <summary>
        /// Finds the guest that owns the token. A successful search counts as a use and extends the session.
        /// </summary>
        /// <param name="presentedToken">Token sent by the client.</param>
        /// <returns>
        /// The guest identifier, or <see cref="GuestParticipantCredential.UnresolvedGuestUserId"/> when the token is
        /// missing, unknown or expired.
        /// </returns>
        int ResolveGuestUserId(string presentedToken);
    }
}
