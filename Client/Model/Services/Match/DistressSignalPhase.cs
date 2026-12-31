namespace Model.Services
{
    /// <summary>Classifies the steps of a distress signal.</summary>
    public enum DistressSignalPhase
    {
        None,
        VotingToUse,
        VotingDirection,
        SelectingCard,
        Completed
    }
}
