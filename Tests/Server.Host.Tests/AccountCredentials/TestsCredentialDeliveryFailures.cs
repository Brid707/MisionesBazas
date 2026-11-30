using System;
using System.IO;
using System.Linq;
using System.Reflection;

using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Host.Tests
{
    [TestFixture]
    public sealed class TestsCredentialDeliveryFailures
    {
        [Test]
        public void CreateCredentialHost_ConfigurationDirectoryIsFile_ThrowsIOException()
        {
            string configurationPath = Path.GetTempFileName();
            try
            {

                TestDelegate createHost = () => CreateHost(configurationPath);

                Assert.That(createHost,
                    Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<IOException>());
            }
            finally
            {
                File.Delete(configurationPath);
            }
        }

        [Test]
        public void CreateCredentialHost_UnreadableSecret_FailsWithoutOpeningEndpoint()
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllBytes(Path.Combine(directory, "account-challenge-secret.bin"), new byte[] { 1 });

                TestDelegate createHost = () => CreateHost(directory);

                Assert.That(createHost,
                    Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<System.Security
                    .Cryptography.CryptographicException>());
            }
            finally
            {
                File.Delete(Path.Combine(directory, "account-challenge-secret.bin"));
                Directory.Delete(directory);
            }
        }

        private static void CreateHost(string directory)
        {
            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();
            loggerFactory.CreateLogger(Arg.Any<Type>()).Returns(Substitute.For<ILoggerService>());
            Type hosting = Assembly.Load("Host").GetType("Host.AccountCredentialHosting", true);
            MethodInfo create = hosting.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic, null,
                new[] { typeof(IAccountAccessPolicy), typeof(ILoggerFactory), typeof(string) }, null);
            create.Invoke(null, new object[] { Substitute.For<IAccountAccessPolicy>(), loggerFactory, directory });
        }
    }
}
