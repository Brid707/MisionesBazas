namespace Application.Ports
{
    /// <summary>Invalidates social views after the account transaction has committed.</summary>
    public interface IAccountDeletionPublisher
    {
        void PublishAccountDeleted(int accountUserId, int[] affectedAccountUserIds);
    }
}
