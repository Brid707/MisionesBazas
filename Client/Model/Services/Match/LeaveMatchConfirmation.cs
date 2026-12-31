namespace Model.Services
{
    /// <summary>Confirms that the server processed the departure of the participant.</summary>
    public sealed class LeaveMatchConfirmation
    {
        public bool IsProcessed { get; set; }
    }
}
