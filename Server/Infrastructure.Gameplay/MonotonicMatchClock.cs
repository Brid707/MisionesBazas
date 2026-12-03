using System.Diagnostics;

using Application.Ports;

namespace Infrastructure.Gameplay
{
    /// <summary>Measures elapsed server milliseconds without consulting wall-clock or client time.</summary>
    public sealed class MonotonicMatchClock : IMatchClock
    {
        private readonly Stopwatch _elapsedServerTime = Stopwatch.StartNew();

        public long GetTimestampMilliseconds()
        {
            return _elapsedServerTime.ElapsedMilliseconds;
        }
    }
}
