namespace Model.Services
{
    /// <summary>Confirms the result of a departure resolution vote.</summary>
    public sealed class DepartureResolutionConfirmation
    {
        public MatchDepartureOutcomeStatus ResolutionStatus { get; set; }
    }
}
