using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application.Models
{
    /// <summary>Groups injected match runtime boundaries without extending constructor parameter lists.</summary>
    public sealed record MatchExecutionDependencyContext
    {
        public IMatchClock MatchClock { get; init; }

        public IIdentifierGenerator IdentifierGenerator { get; init; }

        public IMatchParticipantPresence ParticipantPresence { get; init; }

        public ILoggerService Logger { get; init; }

        public IExperienceRepository ExperienceRepository { get; init; }
    }
}
