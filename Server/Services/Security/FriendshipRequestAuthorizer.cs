using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Security
{
    /// <summary>
    /// Validates the <see cref="AccountSessionHeader"/> token through the account access policy.
    /// </summary>
    public sealed class FriendshipRequestAuthorizer : IFriendshipRequestAuthorizer
    {
        private const string RequestRejectedTemplate =
            "Social request rejected because the session does not belong to user {UserId}.";

        private readonly IAccountAccessPolicy _accountAccessPolicy;
        private readonly ILoggerService _logger;

        public FriendshipRequestAuthorizer(IAccountAccessPolicy accountAccessPolicy, ILoggerService logger)
        {
            _accountAccessPolicy = accountAccessPolicy;
            _logger = logger;
        }

        public bool IsRequestAllowed(int requesterUserId)
        {
            bool isAllowed = _accountAccessPolicy.IsAccountOperationAllowed(requesterUserId,
                AccountSessionHeader.ReadCurrentAccountSessionToken());
            if (!isAllowed)
            {
                _logger.Warning(RequestRejectedTemplate, requesterUserId);
            }

            return isAllowed;
        }
    }
}
