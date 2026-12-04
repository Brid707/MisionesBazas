using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Model.Services;
using NUnit.Framework;
using TestSupport;

namespace Client.Model.Tests.Security
{
    [TestFixture]
    public sealed class TestsClientAppConfig
    {
        private const string ClientFolder = "Client";
        private const string ViewProjectFolder = "ClientTrickTakingMissions";
        private const string ModelProjectFolder = "Model";
        private const string ViewConfigFile = "App.config";
        private const string ModelConfigFile = "app.config";
        private const string ExpectedCertificateSubject = "TrickTakingMissionsClient";

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void NetTcpBindings_ClientConfiguration_AreDefined(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> bindings = LoadNetTcpBindings(rootFolder, projectFolder, fileName);

            Assert.That(bindings, Is.Not.Empty);
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void NetTcpBindings_SecurityMode_EnforcesTransport(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> bindings = LoadNetTcpBindings(rootFolder, projectFolder, fileName);

            string[] modes = bindings.Select(binding => binding.Element("security")?.Attribute("mode")?.Value)
                .ToArray();

            Assert.That(modes, Is.All.EqualTo("Transport"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void NetTcpBindings_ClientCredentialType_EnforcesCertificate(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> bindings = LoadNetTcpBindings(rootFolder, projectFolder, fileName);

            string[] credentialTypes = bindings
                .Select(binding => binding.Element("security")?.Element("transport")
                    ?.Attribute("clientCredentialType")?.Value)
                .ToArray();

            Assert.That(credentialTypes, Is.All.EqualTo("Certificate"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void NetTcpBindings_ProtectionLevel_EnforcesEncryptAndSign(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> bindings = LoadNetTcpBindings(rootFolder, projectFolder, fileName);

            string[] protectionLevels = bindings
                .Select(binding => binding.Element("security")?.Element("transport")
                    ?.Attribute("protectionLevel")?.Value)
                .ToArray();

            Assert.That(protectionLevels, Is.All.EqualTo("EncryptAndSign"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void NetTcpBindings_SslProtocols_EnforcesTls12(string rootFolder, string projectFolder, string fileName)
        {
            List<XElement> bindings = LoadNetTcpBindings(rootFolder, projectFolder, fileName);

            string[] protocols = bindings
                .Select(binding => binding.Element("security")?.Element("transport")
                    ?.Attribute("sslProtocols")?.Value)
                .ToArray();

            Assert.That(protocols, Is.All.EqualTo("Tls12"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ClientCertificate_FindValue_MatchesClientSubject(string rootFolder, string projectFolder,
            string fileName)
        {
            XElement clientCert = LoadClientCredentials(rootFolder, projectFolder, fileName)
                .Element("clientCertificate");

            string findValue = clientCert?.Attribute("findValue")?.Value;

            Assert.That(findValue, Is.EqualTo(ExpectedCertificateSubject));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ClientCertificate_StoreLocation_UsesCurrentUser(string rootFolder, string projectFolder,
            string fileName)
        {
            XElement clientCert = LoadClientCredentials(rootFolder, projectFolder, fileName)
                .Element("clientCertificate");

            string storeLocation = clientCert?.Attribute("storeLocation")?.Value;

            Assert.That(storeLocation, Is.EqualTo("CurrentUser"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ClientCertificate_StoreName_UsesPersonalStore(string rootFolder, string projectFolder,
            string fileName)
        {
            XElement clientCert = LoadClientCredentials(rootFolder, projectFolder, fileName)
                .Element("clientCertificate");

            string storeName = clientCert?.Attribute("storeName")?.Value;

            Assert.That(storeName, Is.EqualTo("My"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ServerAuthentication_ValidationMode_UsesChainTrust(string rootFolder, string projectFolder,
            string fileName)
        {
            XElement serverAuth = LoadClientCredentials(rootFolder, projectFolder, fileName)
                .Element("serviceCertificate")?.Element("authentication");

            string validationMode = serverAuth?.Attribute("certificateValidationMode")?.Value;

            Assert.That(validationMode, Is.EqualTo("ChainTrust"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ServerAuthentication_RevocationMode_UsesNoCheck(string rootFolder, string projectFolder,
            string fileName)
        {
            XElement serverAuth = LoadClientCredentials(rootFolder, projectFolder, fileName)
                .Element("serviceCertificate")?.Element("authentication");

            string revocationMode = serverAuth?.Attribute("revocationMode")?.Value;

            Assert.That(revocationMode, Is.EqualTo("NoCheck"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ServerAuthentication_TrustedStoreLocation_UsesCurrentUser(string rootFolder, string projectFolder,
            string fileName)
        {
            XElement serverAuth = LoadClientCredentials(rootFolder, projectFolder, fileName)
                .Element("serviceCertificate")?.Element("authentication");

            string storeLocation = serverAuth?.Attribute("trustedStoreLocation")?.Value;

            Assert.That(storeLocation, Is.EqualTo("CurrentUser"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ClientEndpoints_ClientConfiguration_AreDefined(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> endpoints = LoadClientEndpoints(rootFolder, projectFolder, fileName);

            Assert.That(endpoints, Is.Not.Empty);
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ClientEndpoints_BehaviorConfiguration_UsesTlsClientBehavior(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> endpoints = LoadClientEndpoints(rootFolder, projectFolder, fileName);

            string[] behaviors = endpoints.Select(endpoint => endpoint.Attribute("behaviorConfiguration")?.Value)
                .ToArray();

            Assert.That(behaviors, Is.All.EqualTo("TlsClientBehavior"));
        }

        [TestCase(ClientFolder, ViewProjectFolder, ViewConfigFile)]
        [TestCase(ClientFolder, ModelProjectFolder, ModelConfigFile)]
        public void ClientEndpoints_DnsIdentity_MatchesServerTlsCertificate(string rootFolder, string projectFolder,
            string fileName)
        {
            List<XElement> endpoints = LoadClientEndpoints(rootFolder, projectFolder, fileName);

            string[] dnsValues = endpoints
                .Select(endpoint => endpoint.Element("identity")?.Element("dns")?.Attribute("value")?.Value)
                .ToArray();

            Assert.That(dnsValues, Is.All.EqualTo(ServerEndpointConfig.ServerTlsCertificateDnsName));
        }

        private static XDocument LoadDocument(string rootFolder, string projectFolder, string fileName)
        {
            string configPath = RepositoryPathResolver.ResolveFile(new[] { rootFolder, projectFolder, fileName });
            return XDocument.Load(configPath);
        }

        private static List<XElement> LoadNetTcpBindings(string rootFolder, string projectFolder, string fileName)
        {
            return LoadDocument(rootFolder, projectFolder, fileName)
                .Descendants("netTcpBinding").Elements("binding").ToList();
        }

        private static XElement LoadClientCredentials(string rootFolder, string projectFolder, string fileName)
        {
            return LoadDocument(rootFolder, projectFolder, fileName).Descendants("clientCredentials").Single();
        }

        private static List<XElement> LoadClientEndpoints(string rootFolder, string projectFolder, string fileName)
        {
            return LoadDocument(rootFolder, projectFolder, fileName)
                .Descendants("client").Elements("endpoint").ToList();
        }
    }
}
