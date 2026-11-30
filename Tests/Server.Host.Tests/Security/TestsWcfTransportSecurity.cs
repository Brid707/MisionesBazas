using System;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Reflection;
using System.Security.Authentication;
using System.ServiceModel;
using System.Xml.Linq;
using NUnit.Framework;

namespace Server.Host.Tests.Security
{
    [TestFixture]
    public sealed class TestsWcfTransportSecurity
    {
        [Test]
        public void HostAppConfig_EnforcesMutualTls12AndNoInsecureBindings()
        {
            string configPath = ResolveRepositoryFile("Server", "Host", "App.config");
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

            XElement credentials = document.Descendants("serviceCredentials").Single();
            XElement serviceCert = credentials.Element("serviceCertificate");
            XElement clientAuth = credentials.Element("clientCertificate")?.Element("authentication");
            Assert.That(serviceCert?.Attribute("findValue")?.Value, Is.EqualTo("TrickTakingMissionsServer"));
            Assert.That(serviceCert?.Attribute("storeLocation")?.Value, Is.EqualTo("CurrentUser"));
            Assert.That(serviceCert?.Attribute("storeName")?.Value, Is.EqualTo("My"));
            Assert.That(clientAuth?.Attribute("certificateValidationMode")?.Value, Is.EqualTo("ChainTrust"));
            Assert.That(clientAuth?.Attribute("revocationMode")?.Value, Is.EqualTo("NoCheck"));
            Assert.That(clientAuth?.Attribute("trustedStoreLocation")?.Value, Is.EqualTo("CurrentUser"));

            var tcpEndpoints = document.Descendants("service")
                .Elements("endpoint")
                .Where(element => element.Attribute("binding")?.Value == "netTcpBinding")
                .ToList();
            Assert.That(tcpEndpoints, Is.Not.Empty);
            foreach (XElement endpoint in tcpEndpoints)
            {
                Assert.That(endpoint.Attribute("bindingConfiguration")?.Value, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public void ProfileImageHosting_CreateBinding_EnforcesMutualTls12()
        {
            Type hostingType = Assembly.Load("Host").GetType("Host.ProfileImageHosting", true);
            MethodInfo createBinding = hostingType.GetMethod("CreateBinding",
                BindingFlags.Static | BindingFlags.NonPublic);
            var binding = (NetTcpBinding)createBinding.Invoke(null, null);

            Assert.That(binding.Security.Mode, Is.EqualTo(SecurityMode.Transport));
            Assert.That(binding.Security.Transport.ClientCredentialType,
                Is.EqualTo(TcpClientCredentialType.Certificate));
            Assert.That(binding.Security.Transport.ProtectionLevel, Is.EqualTo(ProtectionLevel.EncryptAndSign));
            Assert.That(binding.Security.Transport.SslProtocols, Is.EqualTo(SslProtocols.Tls12));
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
