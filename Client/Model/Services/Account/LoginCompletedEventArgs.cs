using System;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>
    /// Carries the server outcome when a duplex user authentication request completes.
    /// </summary>
    public sealed class LoginCompletedEventArgs : EventArgs
    {
        public LoginCompletedEventArgs(bool isSuccessful, string message, User user)
        {
            IsSuccessful = isSuccessful;
            Message = message;
            User = user;
        }

        public bool IsSuccessful { get; }

        public string Message { get; }

        public User User { get; }
    }
}
