using System;

namespace Application.Ports
{
    /// <summary>Provides authoritative UTC wall-clock timestamps to application use cases.</summary>
    public interface ISystemClock
    {
        DateTime UtcNow { get; }
    }
}
