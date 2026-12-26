using System;

namespace Application.Models
{
    /// <summary>Separates rejected anonymizations from successful outcomes with private cleanup data.</summary>
    public sealed class AccountAnonymizationOutcome
    {
        private const string InvalidRejectionMessage = "A deleted account cannot be represented as a rejection.";
        private readonly int[] _affectedAccountUserIds;

        private AccountAnonymizationOutcome(AccountDeletionStatus status, Guid profileImageId,
            int[] affectedAccountUserIds)
        {
            Status = status;
            ProfileImageId = profileImageId;
            _affectedAccountUserIds = (int[])affectedAccountUserIds.Clone();
        }

        public AccountDeletionStatus Status { get; }

        public Guid ProfileImageId { get; }

        public int[] AffectedAccountUserIds => (int[])_affectedAccountUserIds.Clone();

        public static AccountAnonymizationOutcome CreateDeleted(Guid profileImageId, int[] affectedAccountUserIds)
        {
            return new AccountAnonymizationOutcome(AccountDeletionStatus.Deleted, profileImageId,
                affectedAccountUserIds ?? Array.Empty<int>());
        }

        public static AccountAnonymizationOutcome CreateRejected(AccountDeletionStatus status)
        {
            if (!Enum.IsDefined(typeof(AccountDeletionStatus), status))
            {
                throw new ArgumentOutOfRangeException(nameof(status));
            }

            if (status == AccountDeletionStatus.Deleted)
            {
                throw new ArgumentException(InvalidRejectionMessage, nameof(status));
            }

            return new AccountAnonymizationOutcome(status, Guid.Empty, Array.Empty<int>());
        }
    }
}
