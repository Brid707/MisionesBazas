using Application.Models;
using Domain;

namespace Application.Ports
{
    /// <summary>
    /// Checks bans before issuing sessions and authorizes protected operations with those sessions.
    /// </summary>
    public interface IAccountAccessPolicy
    {
        /// <summary>Returns the persisted sanction state used for a private login restriction notice.</summary>
        ChatAccountInfractionState GetAccountBanState(int accountUserId);

        string CreateAllowedAccountSession(int accountUserId);

        /// <summary>Checks that the active session belongs to the account, without querying storage.</summary>
        /// <param name="accountUserId">The account that requests the operation.</param>
        /// <param name="accountSessionToken">The token issued at sign-in.</param>
        /// <returns>True when the session is active and belongs to the account.</returns>
        bool IsAccountOperationAllowed(int accountUserId, string accountSessionToken);

        /// <summary>Resolves an active session without querying storage, because bans revoke sessions.</summary>
        /// <param name="accountSessionToken">The token issued at sign-in.</param>
        /// <returns>The account identifier, or zero without an active session.</returns>
        int ResolveAllowedAccountUserId(string accountSessionToken);

        /// <summary>Resolves an active session and verifies the persisted ban before sensitive changes.</summary>
        /// <param name="accountSessionToken">The token issued at sign-in.</param>
        /// <returns>The account identifier, or zero without an active session or with an active ban.</returns>
        /// <exception cref="ChatModerationPersistenceException">Thrown when the ban state is unavailable.</exception>
        int ResolveUnbannedAccountUserId(string accountSessionToken);

        void RevokeAccountSessions(int accountUserId);
    }
}
