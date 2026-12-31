using System;
using System.IO;
using System.Windows;
using System.Windows.Markup;

using ViewModel.Models;

namespace View.Services
{
    /// <summary>Translates credential presentation failures without exposing WPF to ViewModel.</summary>
    internal static class AccountCredentialPresentationBoundary
    {
        private const string PresentationFailureMessage = "The account credential view could not be displayed.";

        public static T Execute<T>(Func<T> presentationOperation)
        {
            try
            {
                return presentationOperation();
            }
            catch (XamlParseException ex)
            {
                throw new AccountCredentialDialogException(PresentationFailureMessage, ex);
            }
            catch (ResourceReferenceKeyNotFoundException ex)
            {
                throw new AccountCredentialDialogException(PresentationFailureMessage, ex);
            }
            catch (IOException ex)
            {
                throw new AccountCredentialDialogException(PresentationFailureMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new AccountCredentialDialogException(PresentationFailureMessage, ex);
            }
        }
    }
}
