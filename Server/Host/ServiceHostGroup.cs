using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;

namespace Host
{
    /// <summary>Opens the service hosts in registration order and stops them in reverse order.</summary>
    internal sealed class ServiceHostGroup
    {
        private readonly List<ServiceHost> _serviceHosts = new List<ServiceHost>();

        internal void Add(ServiceHost serviceHost)
        {
            _serviceHosts.Add(serviceHost);
        }

        internal void OpenAll()
        {
            foreach (ServiceHost serviceHost in _serviceHosts)
            {
                serviceHost.Open();
            }
        }

        internal void CloseAll()
        {
            foreach (ServiceHost serviceHost in Enumerable.Reverse(_serviceHosts))
            {
                serviceHost.Close();
            }
        }

        /// <summary>Releases every host at once; it has no effect on the ones already closed.</summary>
        internal void AbortAll()
        {
            foreach (ServiceHost serviceHost in Enumerable.Reverse(_serviceHosts))
            {
                serviceHost.Abort();
            }
        }
    }
}
