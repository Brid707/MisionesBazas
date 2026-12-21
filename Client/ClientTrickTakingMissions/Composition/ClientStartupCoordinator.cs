using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.ServiceModel.Security;
using System.Windows;
using System.Windows.Markup;

namespace View.Composition
{
    /// <summary>Translates predictable startup failures and releases resources when initialization fails.</summary>
    internal sealed class ClientStartupCoordinator
    {
        private readonly Action _initializeClient;
        private readonly Action<ClientStartupFailureKind, string> _reportFailure;
        private readonly Action _releaseResources;

        internal ClientStartupCoordinator(Action initializeClient,
            Action<ClientStartupFailureKind, string> reportFailure, Action releaseResources)
        {
            _initializeClient = initializeClient;
            _reportFailure = reportFailure;
            _releaseResources = releaseResources;
        }

        internal bool TryStart()
        {
            bool hasStarted = false;
            try
            {
                _initializeClient();
                hasStarted = true;
            }
            catch (ConfigurationErrorsException ex)
            {
                _reportFailure(ClientStartupFailureKind.Configuration, ex.GetType().Name);
            }
            catch (UriFormatException ex)
            {
                _reportFailure(ClientStartupFailureKind.Configuration, ex.GetType().Name);
            }
            catch (CultureNotFoundException ex)
            {
                _reportFailure(ClientStartupFailureKind.Configuration, ex.GetType().Name);
            }
            catch (TypeInitializationException ex) when (ex.InnerException is ConfigurationErrorsException)
            {
                _reportFailure(ClientStartupFailureKind.Configuration, ex.InnerException.GetType().Name);
            }
            catch (UnauthorizedAccessException ex)
            {
                _reportFailure(ClientStartupFailureKind.Storage, ex.GetType().Name);
            }
            catch (IOException ex)
            {
                _reportFailure(ClientStartupFailureKind.Storage, ex.GetType().Name);
            }
            catch (SecurityException ex)
            {
                _reportFailure(ClientStartupFailureKind.Security, ex.GetType().Name);
            }
            catch (CryptographicException ex)
            {
                _reportFailure(ClientStartupFailureKind.Security, ex.GetType().Name);
            }
            catch (SecurityNegotiationException ex)
            {
                _reportFailure(ClientStartupFailureKind.Security, ex.GetType().Name);
            }
            catch (CommunicationException ex)
            {
                _reportFailure(ClientStartupFailureKind.Connection, ex.GetType().Name);
            }
            catch (TimeoutException ex)
            {
                _reportFailure(ClientStartupFailureKind.Connection, ex.GetType().Name);
            }
            catch (XamlParseException ex)
            {
                _reportFailure(ClientStartupFailureKind.Resources, ex.GetType().Name);
            }
            catch (ResourceReferenceKeyNotFoundException ex)
            {
                _reportFailure(ClientStartupFailureKind.Resources, ex.GetType().Name);
            }
            finally
            {
                if (!hasStarted)
                {
                    _releaseResources();
                }
            }
            return hasStarted;
        }
    }
}
