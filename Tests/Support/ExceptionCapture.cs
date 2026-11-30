using System;
using System.Threading.Tasks;

namespace TestSupport
{
    /// <summary>Captures an expected failure for inspecting its metadata without adding an assertion.</summary>
    internal static class ExceptionCapture
    {
        internal static TException Capture<TException>(Action operation)
        where TException : Exception
        {
            TException failure = null;
            try
            {
                operation();
            }
            catch (TException ex)
            {
                failure = ex;
            }

            return failure;
        }

        internal static async Task<TException> CaptureAsync<TException>(Func<Task> operation)
        where TException : Exception
        {
            TException failure = null;
            try
            {
                await operation();
            }
            catch (TException ex)
            {
                failure = ex;
            }

            return failure;
        }
    }
}
