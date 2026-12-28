using System;
using System.ServiceModel;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Runs WCF requests and turns their transport faults into log entries and connection notices.</summary>
    public interface IWcfFaultHandler
    {
        /// <summary>Runs a request and reports its transport fault without touching the channel.</summary>
        /// <param name="operation">The request to run.</param>
        /// <param name="operationName">The name recorded when the request fails.</param>
        /// <returns>The response, or the default value when a transport fault was reported.</returns>
        Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> operation, string operationName);

        /// <summary>Runs a request and closes its channel before reporting a transport fault.</summary>
        /// <param name="operation">The request to run.</param>
        /// <param name="operationName">The name recorded when the request fails.</param>
        /// <param name="channelAccessor">Provides the channel in use at the moment of the fault.</param>
        /// <returns>The response, or the default value when a transport fault was reported.</returns>
        Task<TResult> ExecuteAndCloseOnFaultAsync<TResult>(Func<Task<TResult>> operation, string operationName,
            Func<ICommunicationObject> channelAccessor);
    }
}
