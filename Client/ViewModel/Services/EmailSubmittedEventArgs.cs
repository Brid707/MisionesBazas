using System;

namespace ViewModel.Services
{
    /// <summary>
    /// Carries the validated email address when advancing to password recovery.
    /// </summary>
    public sealed class EmailSubmittedEventArgs : EventArgs
    {
        public EmailSubmittedEventArgs(string email)
        {
            Email = email;
        }

        public string Email { get; }
    }
}
