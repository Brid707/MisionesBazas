using System;
using System.Threading.Tasks;
using Model.Security;
using Model.Session;

namespace Model.Services
{
    /// <summary>Prevents social work and stale results after the requesting session is invalidated.</summary>
    internal static class SocialSessionRequestRunner
    {
        internal static async Task<TResult> RunAsync<TResult>(Func<Task<TResult>> request, Func<bool> canUseClient)
        {
            TResult result = default(TResult);
            using (var scope = new AccountSessionRequestScope(UserSession.Current))
            {
                if (scope.CanSendRequest && canUseClient())
                {
                    result = await request();
                    if (SocialSessionFaultClassifier.IsSessionRequiredResult(result))
                    {
                        scope.InvalidateSession();
                    }
                    if (!scope.CanSendRequest || !canUseClient())
                    {
                        result = default(TResult);
                    }
                }
            }
            return result;
        }
    }
}
