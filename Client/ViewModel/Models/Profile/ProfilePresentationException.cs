using System;

namespace ViewModel.Models
{
    /// <summary>Preserves a known profile presentation failure without exposing WPF types to ViewModels.</summary>
    public sealed class ProfilePresentationException : Exception
    {
        public ProfilePresentationException()
        {
        }

        public ProfilePresentationException(string message) : base(message)
        {
        }

        public ProfilePresentationException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
