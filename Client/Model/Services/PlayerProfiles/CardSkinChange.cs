namespace Model.Services
{
    /// <summary>Carries an authenticated card skin change.</summary>
    public sealed class CardSkinChange
    {
        public string AccountSessionToken { get; set; }

        public byte CardSkinId { get; set; }
    }
}
