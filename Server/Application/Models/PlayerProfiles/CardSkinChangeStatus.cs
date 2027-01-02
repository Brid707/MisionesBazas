namespace Application.Models
{
    /// <summary>Describes the result of changing the equipped card skin.</summary>
    public enum CardSkinChangeStatus
    {
        Changed = 1,
        UnknownCardSkin = 2,
        LevelRequired = 3,
        MatchInProgress = 4,
        AccountNotFound = 5
    }
}
