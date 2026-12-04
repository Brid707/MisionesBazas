namespace Model.Session
{
    /// <summary>Retains deletion tombstones for this session to reject late network responses.</summary>
    public interface IAccountAvailability : IAccountDeletionNotifications
    {
        bool IsAccountDeleted(int accountUserId);

        void RecordAccountDeleted(int accountUserId);
    }
}
