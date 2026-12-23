using System;
using System.ServiceModel;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Isolates the existing duplex proxy and its configured attempt deadline for authentication.</summary>
    internal interface ILoginRequestChannel : ICommunicationObject
    {
        TimeSpan ResponseTimeout { get; }

        Task OpenAsync();

        Task LoginAsync(string email, string passwordHash);
    }
}
