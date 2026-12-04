namespace Application.Models
{
    /// <summary>Transport-independent outcomes of deleting the authenticated account.</summary>
    public enum AccountDeletionStatus
    {
        Unavailable = 0,
        Deleted = 1,
        AuthenticationRequired = 2,
        InvalidPassword = 3,
        ActiveParticipation = 4,
        InvalidRequest = 5,
        ResultUnconfirmed = 6
    }
}
