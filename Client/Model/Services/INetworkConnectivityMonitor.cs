using System;

namespace Model.Services
{
    /// <summary>Monitors operating-system network availability changes for the client.</summary>
    public interface INetworkConnectivityMonitor
    {
        bool IsNetworkAvailable { get; }

        event EventHandler<bool> NetworkAvailabilityChanged;
    }
}
