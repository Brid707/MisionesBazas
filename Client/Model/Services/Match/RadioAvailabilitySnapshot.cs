namespace Model.Services
{
    /// <summary>Describes whether a participant can use the radio.</summary>
    public sealed class RadioAvailabilitySnapshot
    {
        public bool IsAvailable { get; set; }

        public RadioCommunicationFailureReason FailureReason { get; set; }
    }
}
