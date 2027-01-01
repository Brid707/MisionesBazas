using System;

namespace Persistence.Repository
{
    /// <summary>Groups the connection operations and the pace used to detect a database recovery.</summary>
    internal sealed class DatabaseRecoveryDependencyContext
    {
        public Action ProbeConnection { get; set; }

        public Action ClearConnectionPools { get; set; }

        public TimeSpan ProbeInterval { get; set; }
    }
}
