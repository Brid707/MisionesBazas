using Application.Ports;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Host
{
    /// <summary>Connects the application deletion event to the existing social callback transport.</summary>
    internal sealed class AccountDeletionPublisher : IAccountDeletionPublisher
    {
        private readonly ILoggerService _logger;

        public AccountDeletionPublisher(ILoggerService logger)
        {
            _logger = logger;
        }

        public void PublishAccountDeleted(int accountUserId, int[] affectedAccountUserIds)
        {
            FriendshipService.NotifyAccountDeleted(accountUserId, _logger);
        }
    }
}
