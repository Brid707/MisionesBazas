using System;
using System.Net.Security;
using System.Reflection;
using System.Security.Authentication;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageClient
    {
        [Test]
        public async Task GetProfileImageAsync_InvalidEndpoint_ReturnsControlledFailureAsync()
        {
            using (var client = new ProfileImageClient("not a valid absolute URI", Substitute.For<ILoggerService>()))
            {
                ProfileImageOperationException failure = null;

                try
                {
                    await client.GetProfileImageAsync(Guid.NewGuid());
                }
                catch (ProfileImageOperationException ex)
                {
                    failure = ex;
                }

                Assert.That(failure, Is.Not.Null.And.Property("InnerException").Not.Null);
            }
        }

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
            MethodInfo createBinding = typeof(ProfileImageClient).GetMethod("CreateBinding",
                BindingFlags.Static | BindingFlags.NonPublic);
            return (NetTcpBinding)createBinding.Invoke(null, null);
        }
    }
}
