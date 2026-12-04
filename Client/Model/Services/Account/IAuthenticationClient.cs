using System;

namespace Model.Services
{
    /// <summary>Provides transport-independent user authentication requests and callback events.</summary>
    public interface IAuthenticationClient : IDisposable
    {
        event EventHandler<LoginCompletedEventArgs> LoginCompleted;

        event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        bool SubmitLogin(string email, string plainPassword);
    }
}
