using System;

namespace Model.Services
{
    /// <summary>Contains a card play to submit.</summary>
    public sealed class CardPlaySubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public Guid CardPlaySubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public int CardId { get; set; }

        public int MissionAttemptId { get; set; }
    }
}
