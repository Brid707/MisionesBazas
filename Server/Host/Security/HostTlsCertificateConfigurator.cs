using System;
using System.Configuration;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
using System.ServiceModel.Security;

namespace Host.Security
{
    /// <summary>
    /// Configures mutual TLS X.509 server credentials and client certificate validation on programmatic WCF hosts.
    /// </summary>
    internal static class HostTlsCertificateConfigurator
    {
        private const string CertificateSubjectSettingKey = "ServerTlsCertificateSubject";
        private const string DefaultCertificateSubject = "TrickTakingMissionsServer";

        internal static void Configure(ServiceHost host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            string subjectName = ConfigurationManager.AppSettings[CertificateSubjectSettingKey];
            if (string.IsNullOrWhiteSpace(subjectName))
            {
                subjectName = DefaultCertificateSubject;
            }

            host.Credentials.ServiceCertificate.SetCertificate(
                StoreLocation.CurrentUser,
                StoreName.My,
                X509FindType.FindBySubjectName,
                subjectName);
            host.Credentials.ClientCertificate.Authentication.CertificateValidationMode =
                X509CertificateValidationMode.ChainTrust;
            host.Credentials.ClientCertificate.Authentication.RevocationMode =
                X509RevocationMode.NoCheck;
            host.Credentials.ClientCertificate.Authentication.TrustedStoreLocation =
                StoreLocation.CurrentUser;
        }
    }
}
