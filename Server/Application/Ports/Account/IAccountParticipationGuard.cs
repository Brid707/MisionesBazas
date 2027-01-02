namespace Application.Ports
{
    /// <summary>Checks authoritative lobby membership while the account admission lock is held.</summary>
    public interface IAccountParticipationGuard
    {
        bool HasActiveParticipation(int accountUserId);

        bool HasActiveMatch(int accountUserId);
    }
}
