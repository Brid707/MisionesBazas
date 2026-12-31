using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the ports required to validate and commit scheduled mission transitions.</summary>
    internal sealed record MatchTransitionExecutionDependencyContext
    {
        public IMatchStateStore MatchStateStore { get; init; }

        public IMatchClock MatchClock { get; init; }

        public IMatchParticipantPresence ParticipantPresence { get; init; }
    }
}
