namespace View.Views
{
    /// <summary>
    /// Groups the visual content, icon tone, and button labels displayed by <see cref="GameNoticeDialogWindow"/>.
    /// </summary>
    public sealed class GameNoticeOptions
    {
        public string Title { get; set; }

        public string Message { get; set; }

        public GameNoticeKind NoticeKind { get; set; } = GameNoticeKind.Error;

        public string PrimaryButtonText { get; set; }

        public string SecondaryButtonText { get; set; }

        public string IconResourceUri { get; set; }
    }
}
