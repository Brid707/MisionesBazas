namespace Model.Services
{
    /// <summary>Contains the infraction points that a participant accumulated in the chat.</summary>
    public sealed class ChatInfractionNotice
    {
        public int CurrentMessageInfractionPoints { get; set; }

        public int AccumulatedChatInfractionPoints { get; set; }

        public int ChatInfractionPointThreshold { get; set; }

        public int RemainingChatInfractionPointsBeforeBan { get; set; }
    }
}
