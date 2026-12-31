namespace Model.Services
{
    /// <summary>Classifies the stages of a mission attempt.</summary>
    public enum MissionPreparationStage
    {
        None,
        RoleSelection,
        BlindResponses,
        AssigneeSelection,
        ObjectiveDrafting,
        PlayingTricks,
        Finished,
        HeartNineIdentification,
        TrickDistributionSelection
    }
}
