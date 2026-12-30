namespace View.Properties.Langs
{
    /// <summary>Exposes localized labels for the redesigned scoreboard window without editing generated accessors.</summary>
    public static class ScoreBoardResources
    {
        public static string ScoreBoard_Header_Title =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Header_Title), Resources.Culture);

        public static string ScoreBoard_Header_Subtitle =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Header_Subtitle), Resources.Culture);

        public static string ScoreBoard_Label_LevelShort =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Label_LevelShort), Resources.Culture);

        public static string ScoreBoard_Label_XpUnit =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Label_XpUnit), Resources.Culture);

        public static string ScoreBoard_Label_Loading =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Label_Loading), Resources.Culture);

        public static string ScoreBoard_Label_EmptyTitle =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Label_EmptyTitle), Resources.Culture);

        public static string ScoreBoard_Label_EmptyDescription =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Label_EmptyDescription), Resources.Culture);

        public static string ScoreBoard_Label_PlayerCountFormat =>
            Resources.ResourceManager.GetString(nameof(ScoreBoard_Label_PlayerCountFormat), Resources.Culture);
    }
}
