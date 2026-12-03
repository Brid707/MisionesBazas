using System;

using Application.Ports;

namespace Infrastructure.Gameplay
{
    /// <summary>Provides system UTC timestamps for runtime use cases.</summary>
    public sealed class SystemClock : ISystemClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
