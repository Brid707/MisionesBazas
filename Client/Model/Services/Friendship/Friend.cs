namespace Model.Services
{
    /// <summary>Describes a confirmed friend and their presence.</summary>
    public sealed class Friend
    {
        public int UserId { get; set; }

        public string Username { get; set; }

        public bool IsOnline { get; set; }
    }
}
