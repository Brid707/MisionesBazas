namespace Model.Services
{
    /// <summary>Classifies the actions that a participant can take during a distress signal.</summary>
    public enum DistressSignalActionType
    {
        None,
        ProposeUsage,
        VoteUsage,
        VoteDirection,
        SubmitPassCard,
        CancelProposal
    }
}
