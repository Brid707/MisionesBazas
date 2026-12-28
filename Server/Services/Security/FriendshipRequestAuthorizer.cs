using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Security
{
    /// <summary>
    /// Validates the <see cref="AccountSessionHeader"/> token through the account access policy. Requests are rejected
    /// when the policy cannot be evaluated.
    /// </summary>
    public sealed class FriendshipRequestAuthorizer : IFriendshipRequestAuthorizer
    {
        private const string RequestRejectedTemplate =
            "Social request rejected because the session does not belong to user {UserId}.";
        private const string PolicyUnavailableTemplate =
            "Social request rejected because the access policy could not be evaluated for user {UserId}.";

        private readonly IAccountAccessPolicy _accountAccessPolicy;
        private readonly ILoggerService _logger;

        public FriendshipRequestAuthorizer(IAccountAccessPolicy accountAccessPolicy, ILoggerService logger)
        {
            _accountAccessPolicy = accountAccessPolicy;
            _logger = logger;
        }

        public bool IsRequestAllowed(int requesterUserId)
        {
            bool isAllowed = false;
            try
            {
                isAllowed = _accountAccessPolicy.IsAccountOperationAllowed(requesterUserId,
                    AccountSessionHeader.ReadCurrentAccountSessionToken());
                if (!isAllowed)
                {
                    _logger.Warning(RequestRejectedTemplate, requesterUserId);
                }
            }
            catch (ChatModerationPersistenceException ex)
            {
                _logger.Error(ex, PolicyUnavailableTemplate, requesterUserId);
            }

            return isAllowed;
        }
    }
}
