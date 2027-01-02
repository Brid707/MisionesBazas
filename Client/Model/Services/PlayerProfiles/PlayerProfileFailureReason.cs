namespace Model.Services
{
    /// <summary>Classifies the reasons the server gives for rejecting a profile request.</summary>
    public enum PlayerProfileFailureReason
    {
        AccessDenied,
        InvalidBiography,
        ProfileUnavailable,
        ProfileNotFound,
        InvalidCardSkin,
        CardSkinLocked,
        MatchInProgress
    }
}
