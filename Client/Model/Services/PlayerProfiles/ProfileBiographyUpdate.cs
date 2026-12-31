namespace Model.Services
{
    /// <summary>Carries an authenticated biography change.</summary>
    public sealed class ProfileBiographyUpdate
    {
        public string AccountSessionToken { get; set; }

        public string Biography { get; set; }
    }
}
