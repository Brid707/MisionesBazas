using System;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using ViewModel.Models;

namespace View.Services
{
    /// <summary>Translates known own-profile presentation failures while preserving their original cause.</summary>
    internal static class ProfilePresentationBoundary
    {
        private const string PresentationFailureMessage = "The own profile view could not be displayed.";

        internal static T Execute<T>(Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (XamlParseException ex)
            {
                throw new ProfilePresentationException(PresentationFailureMessage, ex);
            }
            catch (ResourceReferenceKeyNotFoundException ex)
            {
                throw new ProfilePresentationException(PresentationFailureMessage, ex);
            }
            catch (IOException ex)
            {
                throw new ProfilePresentationException(PresentationFailureMessage, ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new ProfilePresentationException(PresentationFailureMessage, ex);
            }
        }
    }
}
