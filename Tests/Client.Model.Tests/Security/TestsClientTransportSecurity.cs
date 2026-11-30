using System;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Reflection;
using System.Security.Authentication;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Xml.Linq;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Security
{
    [TestFixture]
    public sealed class TestsClientTransportSecurity
    {
        [TestCase("Client", "ClientTrickTakingMissions", "App.config")]
        [TestCase("Client", "Model", "app.config")]
        public void ClientAppConfigs_EnforceMutualTls12AndDnsIdentity(string part1, string part2, string fileName)
        {
            string configPath = ResolveRepositoryFile(part1, part2, fileName);
            XDocument document = XDocument.Load(configPath);

            var bindings = document.Descendants("netTcpBinding").Elements("binding").ToList();
            Assert.That(bindings, Is.Not.Empty);
            foreach (XElement binding in bindings)
            {
                XElement security = binding.Element("security");
                XElement transport = security?.Element("transport");
                Assert.That(security?.Attribute("mode")?.Value, Is.EqualTo("Transport"));
                Assert.That(transport?.Attribute("clientCredentialType")?.Value, Is.EqualTo("Certificate"));
                Assert.That(transport?.Attribute("protectionLevel")?.Value, Is.EqualTo("EncryptAndSign"));
                Assert.That(transport?.Attribute("sslProtocols")?.Value, Is.EqualTo("Tls12"));
            }

            XElement credentials = document.Descendants("clientCredentials").Single();
            XElement clientCert = credentials.Element("clientCertificate");
            XElement serverAuth = credentials.Element("serviceCertificate")?.Element("authentication");
            Assert.That(clientCert?.Attribute("findValue")?.Value, Is.EqualTo("TrickTakingMissionsClient"));
            Assert.That(clientCert?.Attribute("storeLocation")?.Value, Is.EqualTo("CurrentUser"));
            Assert.That(clientCert?.Attribute("storeName")?.Value, Is.EqualTo("My"));
            Assert.That(serverAuth?.Attribute("certificateValidationMode")?.Value, Is.EqualTo("ChainTrust"));
            Assert.That(serverAuth?.Attribute("revocationMode")?.Value, Is.EqualTo("NoCheck"));
            Assert.That(serverAuth?.Attribute("trustedStoreLocation")?.Value, Is.EqualTo("CurrentUser"));

            var endpoints = document.Descendants("client").Elements("endpoint").ToList();
            Assert.That(endpoints, Is.Not.Empty);
            foreach (XElement endpoint in endpoints)
            {
                Assert.That(endpoint.Attribute("behaviorConfiguration")?.Value, Is.EqualTo("TlsClientBehavior"));
                string dnsValue = endpoint.Element("identity")?.Element("dns")?.Attribute("value")?.Value;
                Assert.That(dnsValue, Is.EqualTo(ServerEndpointConfig.ServerTlsCertificateDnsName));
            }
        }

        [Test]
        public void ProfileImageClient_CreateBinding_EnforcesMutualTls12()
        {
            MethodInfo createBinding = typeof(ProfileImageClient).GetMethod("CreateBinding",
                BindingFlags.Static | BindingFlags.NonPublic);
            var binding = (NetTcpBinding)createBinding.Invoke(null, null);

            Assert.That(binding.Security.Mode, Is.EqualTo(SecurityMode.Transport));
            Assert.That(binding.Security.Transport.ClientCredentialType,
                Is.EqualTo(TcpClientCredentialType.Certificate));
            Assert.That(binding.Security.Transport.ProtectionLevel, Is.EqualTo(ProtectionLevel.EncryptAndSign));
            Assert.That(binding.Security.Transport.SslProtocols, Is.EqualTo(SslProtocols.Tls12));
        }

        [Test]
        public void ServerEndpointConfig_BuildEndpointAddress_AttachesExpectedDnsIdentity()
        {
            EndpointAddress address = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.LobbyServicePath);

            EndpointIdentity expected = EndpointIdentity.CreateDnsIdentity(
                ServerEndpointConfig.ServerTlsCertificateDnsName);
            Assert.That(address.Identity, Is.EqualTo(expected));
        }

        [Test]
        public async Task AccountManagementClient_WhenConfigMissing_RefusesInsecureFallback()
        {
            var logger = Substitute.For<ILoggerService>();
            AuthenticationErrorType? reportedError = null;
            using (var client = new AccountManagementClient(logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;
                AccountRegistrationResult result = await client.RegisterUserAsync("player", "p@example.com", "hash");

                FieldInfo factoryField = typeof(AccountManagementClient).GetField("_channelFactory",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(factoryField.GetValue(client), Is.Null);
                Assert.That(result, Is.Null);
                Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.ConnectionFailed));
            }
        }

        private static string ResolveRepositoryFile(params string[] relativeSegments)
        {
            DirectoryInfo directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            string resolvedPath = null;
            while (directory != null && resolvedPath == null)
            {
                string candidate = Path.Combine(new[] { directory.FullName }.Concat(relativeSegments).ToArray());
                if (File.Exists(candidate))
                {
                    resolvedPath = candidate;
                }

                directory = directory.Parent;
            }

            Assert.That(resolvedPath, Is.Not.Null, "Could not locate repository file from test directory.");
            return resolvedPath;
        }
    }
}
