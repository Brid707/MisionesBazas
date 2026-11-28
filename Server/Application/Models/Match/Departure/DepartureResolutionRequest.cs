using System;
using Domain;

namespace Application.Models
{
    /// <summary>Captures a remaining player's vote after another participant leaves a 4-player match.</summary>
    public sealed record DepartureResolutionRequest
    {
        public string LobbyCode { get; init; }

        public Guid MatchId { get; init; }

        public int MissionAttemptId { get; init; }

        public long ExpectedMatchStateVersion { get; init; }

        public DisconnectionResolutionOption SelectedOption { get; init; }
    }
}
