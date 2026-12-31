namespace Model.Services
{
    /// <summary>Confirms that the server processed a distress signal action.</summary>
    public sealed class DistressSignalConfirmation
    {
        public bool IsExecuted { get; set; }
    }
}
