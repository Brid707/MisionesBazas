using System;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Shares the steps that every duplex and request-reply client repeats around a WCF request.</summary>
    internal static class WcfRequestRunner
    {
        /// <summary>Reopens the client when needed and then starts the request on it.</summary>
        internal static Task<TResult> RunAsync<TResult>(Action ensureClientIsOpen, Func<Task<TResult>> request)
        {
            ensureClientIsOpen();
            return request();
        }

        /// <summary>Adapts a request without a response; a fault propagates instead of returning false.</summary>
        internal static async Task<bool> IsCompletedAsync(Func<Task> command)
        {
            await command();
            return true;
        }
    }
}
