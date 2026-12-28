using System.ServiceModel;

namespace Model.Services
{
    /// <summary>Combines the account management contract with the lifecycle of its client channel.</summary>
    internal interface IAccountManagementServiceChannel : IAccountManagementService, IClientChannel
    {
    }
}
