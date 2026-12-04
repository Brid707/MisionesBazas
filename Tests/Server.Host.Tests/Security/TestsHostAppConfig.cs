using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using TestSupport;

namespace Server.Host.Tests.Security
{
    [TestFixture]
    public sealed class TestsHostAppConfig
    {
        private const string ServerFolder = "Server";
        private const string HostProjectFolder = "Host";
        private const string HostConfigFile = "App.config";
        private const string ExpectedCertificateSubject = "TrickTakingMissionsServer";

        [Test]
        public void NetTcpBindings_HostConfiguration_AreDefined()
        {
            List<XElement> bindings = LoadNetTcpBindings();

            Assert.That(bindings, Is.Not.Empty);
        }

        [Test]
        public void NetTcpBindings_SecurityMode_EnforcesTransport()
        {
            List<XElement> bindings = LoadNetTcpBindings();

            string[] modes = bindings.Select(binding => binding.Element("security")?.Attribute("mode")?.Value)
                .ToArray();

            Assert.That(modes, Is.All.EqualTo("Transport"));
        }

        [Test]
        public void NetTcpBindings_ClientCredentialType_EnforcesCertificate()
        {
            List<XElement> bindings = LoadNetTcpBindings();

            string[] credentialTypes = bindings
                .Select(binding => binding.Element("security")?.Element("transport")
                    ?.Attribute("clientCredentialType")?.Value)
                .ToArray();

            Assert.That(credentialTypes, Is.All.EqualTo("Certificate"));
        }

        [Test]
        public void NetTcpBindings_ProtectionLevel_EnforcesEncryptAndSign()
        {
            List<XElement> bindings = LoadNetTcpBindings();

            string[] protectionLevels = bindings
                .Select(binding => binding.Element("security")?.Element("transport")
                    ?.Attribute("protectionLevel")?.Value)
                .ToArray();

            Assert.That(protectionLevels, Is.All.EqualTo("EncryptAndSign"));
        }

        [Test]
        public void NetTcpBindings_SslProtocols_EnforcesTls12()
        {
            List<XElement> bindings = LoadNetTcpBindings();

            string[] protocols = bindings
                .Select(binding => binding.Element("security")?.Element("transport")
                    ?.Attribute("sslProtocols")?.Value)
                .ToArray();

            Assert.That(protocols, Is.All.EqualTo("Tls12"));
        }

        [Test]
        public void ServiceCertificate_FindValue_MatchesServerSubject()
        {
            XElement serviceCert = LoadServiceCredentials().Element("serviceCertificate");

            string findValue = serviceCert?.Attribute("findValue")?.Value;

            Assert.That(findValue, Is.EqualTo(ExpectedCertificateSubject));
        }

        [Test]
        public void ServiceCertificate_StoreLocation_UsesCurrentUser()
        {
            XElement serviceCert = LoadServiceCredentials().Element("serviceCertificate");

            string storeLocation = serviceCert?.Attribute("storeLocation")?.Value;

            Assert.That(storeLocation, Is.EqualTo("CurrentUser"));
        }

        [Test]
        public void ServiceCertificate_StoreName_UsesPersonalStore()
        {
            XElement serviceCert = LoadServiceCredentials().Element("serviceCertificate");

            string storeName = serviceCert?.Attribute("storeName")?.Value;

            Assert.That(storeName, Is.EqualTo("My"));
        }

        [Test]
        public void ClientAuthentication_ValidationMode_UsesChainTrust()
        {
            XElement clientAuth = LoadServiceCredentials().Element("clientCertificate")?.Element("authentication");

            string validationMode = clientAuth?.Attribute("certificateValidationMode")?.Value;

            Assert.That(validationMode, Is.EqualTo("ChainTrust"));
        }

        [Test]
        public void ClientAuthentication_RevocationMode_UsesNoCheck()
        {
            XElement clientAuth = LoadServiceCredentials().Element("clientCertificate")?.Element("authentication");

            string revocationMode = clientAuth?.Attribute("revocationMode")?.Value;

            Assert.That(revocationMode, Is.EqualTo("NoCheck"));
        }

        [Test]
        public void ClientAuthentication_TrustedStoreLocation_UsesCurrentUser()
        {
            XElement clientAuth = LoadServiceCredentials().Element("clientCertificate")?.Element("authentication");

            string storeLocation = clientAuth?.Attribute("trustedStoreLocation")?.Value;

            Assert.That(storeLocation, Is.EqualTo("CurrentUser"));
        }

        [Test]
        public void ServiceEndpoints_NetTcpEndpoints_AreDefined()
        {
            List<XElement> tcpEndpoints = LoadNetTcpEndpoints();

            Assert.That(tcpEndpoints, Is.Not.Empty);
        }

        [Test]
        public void ServiceEndpoints_NetTcpEndpoints_SpecifyBindingConfiguration()
        {
            List<XElement> tcpEndpoints = LoadNetTcpEndpoints();

            string[] configurations = tcpEndpoints
                .Select(endpoint => endpoint.Attribute("bindingConfiguration")?.Value)
                .ToArray();

            Assert.That(configurations, Is.All.Not.Null.And.All.Not.Empty);
        }

        private static XDocument LoadDocument()
        {
            string configPath = RepositoryPathResolver.ResolveFile(new[]
            {
                ServerFolder, HostProjectFolder, HostConfigFile
            });
            return XDocument.Load(configPath);
        }

        private static List<XElement> LoadNetTcpBindings()
        {
            return LoadDocument().Descendants("netTcpBinding").Elements("binding").ToList();
        }

        private static XElement LoadServiceCredentials()
        {
            return LoadDocument().Descendants("serviceCredentials").Single();
        }

        private static List<XElement> LoadNetTcpEndpoints()
        {
            return LoadDocument().Descendants("service").Elements("endpoint")
                .Where(element => element.Attribute("binding")?.Value == "netTcpBinding").ToList();
        }
    }
}
