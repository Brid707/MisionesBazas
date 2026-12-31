using System;

namespace Model.Services
{
    /// <summary>Contains a distress signal action to submit.</summary>
    public sealed class DistressSignalSubmission
    {
        public Guid MatchId { get; set; }

        public string LobbyCode { get; set; }

        public int MissionAttemptId { get; set; }

        public int CardIdToPass { get; set; }

        public DistressPassDirection SelectedDirection { get; set; }

        public bool IsVoteAccepted { get; set; }

        public DistressSignalActionType ActionType { get; set; }
    }
}
