using System;
using System.Net.NetworkInformation;

namespace Model.Services
{
    /// <summary>
    /// Default implementation backed by <see cref="NetworkChange"/> and <see cref="NetworkInterface"/>.
    /// </summary>
    public sealed class NetworkConnectivityMonitor : INetworkConnectivityMonitor
    {
        private static readonly Lazy<NetworkConnectivityMonitor> LazyInstance =
            new Lazy<NetworkConnectivityMonitor>(() => new NetworkConnectivityMonitor());

        private NetworkConnectivityMonitor()
        {
            NetworkChange.NetworkAvailabilityChanged += OnSystemNetworkAvailabilityChanged;
        }

        public static INetworkConnectivityMonitor Current
        {
            get { return LazyInstance.Value; }
        }

        public event EventHandler<bool> NetworkAvailabilityChanged;

        public bool IsNetworkAvailable
        {
            get { return NetworkInterface.GetIsNetworkAvailable(); }
        }

        private void OnSystemNetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            EventHandler<bool> handler = NetworkAvailabilityChanged;
            if (handler != null)
            {
                handler(this, e != null && e.IsAvailable);
            }
        }
    }
}
