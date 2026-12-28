using System;
using System.Threading.Tasks;

namespace Model.Services
{
    /// <summary>Provides transport-independent user authentication requests and callback events.</summary>
    public interface IAuthenticationClient : IDisposable
    {
        event EventHandler<LoginCompletedEventArgs> LoginCompleted;

        event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        /// <summary>Submits one login attempt and tells whether the server answered it.</summary>
        /// <param name="email">The account email address.</param>
        /// <param name="plainPassword">The password as typed; it is hashed before being sent.</param>
        /// <returns>True when a server response was published; false when it failed or was discarded.</returns>
        Task<bool> IsLoginAnsweredAsync(string email, string plainPassword);
    }
}
