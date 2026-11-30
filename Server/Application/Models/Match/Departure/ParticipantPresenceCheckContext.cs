namespace Application.Models
{
    /// <summary>Groups per-participant presence check inputs and accumulator during a match scan.</summary>
    internal sealed class ParticipantPresenceCheckContext
    {
        public bool IsMissing { get; set; }

        public long NowMilliseconds { get; set; }

        public MatchPresenceScanSummary ScanSummary { get; set; }
    }
}
