using System;
using Application.Ports;

namespace Application.Models
{
    /// <summary>Groups the storage, the recovery signal and the pace used to save deferred experience.</summary>
    public sealed class DeferredExperienceDependencyContext
    {
        private const int DefaultRetryIntervalSeconds = 30;

        public IExperienceRepository ExperienceRepository { get; set; }

        public IDatabaseRecoveryMonitor DatabaseRecoveryMonitor { get; set; }

        public TimeSpan RetryInterval { get; set; } = TimeSpan.FromSeconds(DefaultRetryIntervalSeconds);
    }
}
