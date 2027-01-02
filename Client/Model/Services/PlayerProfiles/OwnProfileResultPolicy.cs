namespace Model.Services
{
    /// <summary>Rejects incomplete own-profile outcomes while allowing an empty biography.</summary>
    public static class OwnProfileResultPolicy
    {
        public static PlayerProfileClientResult NormalizeRead(PlayerProfileClientResult result)
        {
            return result == null || (result.IsSuccessful && result.Profile == null)
                ? CreateUnavailable(false)
                : result;
        }

        public static PlayerProfileClientResult NormalizeSave(PlayerProfileClientResult result)
        {
            return result == null || (result.IsSuccessful &&
                (result.SavedBiography == null || result.IsSaveUnconfirmed))
                ? CreateUnavailable(true)
                : result;
        }

        private static PlayerProfileClientResult CreateUnavailable(bool isSaveUnconfirmed)
        {
            return new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                IsSaveUnconfirmed = isSaveUnconfirmed
            };
        }
    }
}
