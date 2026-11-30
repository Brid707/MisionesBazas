using System.IO;
using System.Linq;
using System.Reflection;
using System;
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
                TargetInvocationException failure = Assert.Throws<TargetInvocationException>(() =>
                    CreateHost(configurationPath));
                Assert.That(failure.InnerException, Is.TypeOf<IOException>());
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
                TargetInvocationException failure = Assert.Throws<TargetInvocationException>(() =>
                    CreateHost(directory));
                Assert.That(failure.InnerException, Is.TypeOf<System.Security.Cryptography.CryptographicException>());
            }
            finally
            {
                File.Delete(Path.Combine(directory, "account-challenge-secret.bin"));
                Directory.Delete(directory);
            }
        }

        private static void CreateHost(string directory)
        {
            var loggerFactory = Substitute.For<ILoggerFactory>();
            loggerFactory.CreateLogger(Arg.Any<Type>()).Returns(Substitute.For<ILoggerService>());
            Type hosting = Assembly.Load("Host").GetType("Host.AccountCredentialHosting", true);
            MethodInfo create = hosting.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic,
                null, new[] { typeof(IAccountAccessPolicy), typeof(ILoggerFactory), typeof(string) }, null);
            create.Invoke(null, new object[] { Substitute.For<IAccountAccessPolicy>(), loggerFactory, directory });
        }
    }
}
