using System;
using System.Net.Security;
using System.Reflection;
using System.Security.Authentication;
using System.ServiceModel;
using NUnit.Framework;

namespace Server.Host.Tests.Security
{
    [TestFixture]
    public sealed class TestsProfileImageHosting
    {
        [Test]
        public void CreateBinding_SecurityMode_EnforcesTransport()
        {
            NetTcpBinding binding = InvokeCreateBinding();

            Assert.That(binding.Security.Mode, Is.EqualTo(SecurityMode.Transport));
        }

        [Test]
        public void CreateBinding_ClientCredentialType_EnforcesCertificate()
        {
            NetTcpBinding binding = InvokeCreateBinding();

            Assert.That(binding.Security.Transport.ClientCredentialType,
                Is.EqualTo(TcpClientCredentialType.Certificate));
        }

        [Test]
        public void CreateBinding_ProtectionLevel_EnforcesEncryptAndSign()
        {
            NetTcpBinding binding = InvokeCreateBinding();

            Assert.That(binding.Security.Transport.ProtectionLevel, Is.EqualTo(ProtectionLevel.EncryptAndSign));
        }

        [Test]
        public void CreateBinding_SslProtocols_EnforcesTls12()
        {
            NetTcpBinding binding = InvokeCreateBinding();

            Assert.That(binding.Security.Transport.SslProtocols, Is.EqualTo(SslProtocols.Tls12));
        }

        private static NetTcpBinding InvokeCreateBinding()
        {
            Type hostingType = Assembly.Load("Host").GetType("Host.ProfileImageHosting", true);
            MethodInfo createBinding = hostingType.GetMethod("CreateBinding",
                BindingFlags.Static | BindingFlags.NonPublic);
            return (NetTcpBinding)createBinding.Invoke(null, null);
        }
    }
}
