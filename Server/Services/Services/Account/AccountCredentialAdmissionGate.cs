using System;

namespace Services.Services
{
    /// <summary>Bounds credential processing globally without allocating entries for untrusted identities.</summary>
    internal sealed class AccountCredentialAdmissionGate
    {
        private const int MaximumRequestsPerMinute = 120;
        private readonly object _synchronization = new object ();
        private DateTime _windowStartedAtUtc = DateTime.UtcNow;
        private int _acceptedRequestCount;
        internal bool TryEnter()
        {
            bool isAccepted;
            lock (_synchronization)
            {
                DateTime now = DateTime.UtcNow;
                if (now - _windowStartedAtUtc >= TimeSpan.FromMinutes(1))
                {
                    _acceptedRequestCount = 0;
                    _windowStartedAtUtc = now;
                }

                isAccepted = _acceptedRequestCount < MaximumRequestsPerMinute;
                if (isAccepted)
                {
                    _acceptedRequestCount++;
                }
            }

            return isAccepted;
        }
    }
}
