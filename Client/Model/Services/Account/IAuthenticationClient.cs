using System;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Provides transport-independent user authentication requests and callback events.</summary>
    public interface IAuthenticationClient : IDisposable
    {
        event EventHandler<LoginCompletedEventArgs> LoginCompleted;

        event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        Task<bool> SubmitLoginAsync(string email, string plainPassword);
    }
}
