using System;

namespace Application.Ports
{
    /// <summary>Receives connection failures and announces when the database accepts connections again.</summary>
    public interface IDatabaseRecoveryMonitor
    {
        event EventHandler DatabaseRecovered;

        void ReportFailure(Exception failure);
    }
}
