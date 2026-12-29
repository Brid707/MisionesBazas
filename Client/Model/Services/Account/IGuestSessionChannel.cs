using System.ServiceModel;

namespace Model.Services
{
    /// <summary>Combines the guest session operation with the lifecycle of its client channel.</summary>
    internal interface IGuestSessionChannel : IGuestSessionService, ICommunicationObject
    {
    }
}
