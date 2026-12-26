using System;
using Domain;

namespace Application.Models
{
    /// <summary>Represents the validated outcome of a user session authentication attempt.</summary>
    public sealed class LoginAuthenticationOutcome
    {
        private const string MissingSessionTokenMessage =
            "A succeeded login authentication outcome requires a non-empty session token.";
        private const string InactiveBanStateMessage =
            "A banned login authentication outcome requires an active permanent or temporary ban.";

        private LoginAuthenticationOutcome(LoginAuthenticationStatus status, AuthenticatedUserData user,
            string accountSessionToken = null)
        {
            Status = status;
            User = user;
            AccountSessionToken = accountSessionToken;
        }

        private LoginAuthenticationOutcome(AuthenticatedUserData user, ChatAccountInfractionState banState,
            DateTime evaluatedAtUtc)
        {
            Status = LoginAuthenticationStatus.AccountBanned;
            User = user;
            IsPermanentBan = banState.IsChatAccountPermanentlyBanned;
            BanEndsAtUtc = banState.ChatAccountBanEndsAtUtc;
            EvaluatedAtUtc = evaluatedAtUtc;
        }

        public LoginAuthenticationStatus Status { get; }

        public AuthenticatedUserData User { get; }

        public string AccountSessionToken { get; }

        public bool IsPermanentBan { get; }

        public DateTime? BanEndsAtUtc { get; }

        public DateTime EvaluatedAtUtc { get; }

        public static LoginAuthenticationOutcome CreateInvalidCredentials()
        {
            return new LoginAuthenticationOutcome(LoginAuthenticationStatus.InvalidCredentials, null);
        }

        public static LoginAuthenticationOutcome CreateEmailVerificationRequired(AuthenticatedUserData user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            return new LoginAuthenticationOutcome(LoginAuthenticationStatus.EmailVerificationRequired, user);
        }

        public static LoginAuthenticationOutcome CreateSucceeded(AuthenticatedUserData user, string accountSessionToken)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            if (string.IsNullOrWhiteSpace(accountSessionToken))
            {
                throw new ArgumentException(MissingSessionTokenMessage, nameof(accountSessionToken));
            }

            return new LoginAuthenticationOutcome(LoginAuthenticationStatus.Succeeded, user, accountSessionToken);
        }

        public static LoginAuthenticationOutcome CreateAccountBanned(AuthenticatedUserData user,
            ChatAccountInfractionState banState, DateTime evaluatedAtUtc)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            if (banState == null)
            {
                throw new ArgumentNullException(nameof(banState));
            }

            if (!banState.IsBannedAt(evaluatedAtUtc))
            {
                throw new ArgumentException(InactiveBanStateMessage, nameof(banState));
            }

            return new LoginAuthenticationOutcome(user, banState, evaluatedAtUtc);
        }
    }
}
