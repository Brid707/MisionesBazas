using System;

namespace Model.Services
{
    /// <summary>Contains a radio communication to submit.</summary>
    public sealed class RadioCommunicationSubmission
    {
        public string LobbyCode { get; set; }

        public Guid MatchId { get; set; }

        public int MissionAttemptId { get; set; }

        public Guid RadioCommunicationSubmissionId { get; set; }

        public long ExpectedMatchStateVersion { get; set; }

        public int CardId { get; set; }

        public RadioCommunicationMarker SelectedMarker { get; set; }
    }
}
