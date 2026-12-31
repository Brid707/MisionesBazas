using System;

namespace ViewModel.Models
{
    /// <summary>Describes a credential dialog presentation failure without exposing WPF types to ViewModels.</summary>
    public sealed class AccountCredentialDialogException : Exception
    {
        public AccountCredentialDialogException()
        {
        }

        public AccountCredentialDialogException(string message) : base(message)
        {
        }

        public AccountCredentialDialogException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
