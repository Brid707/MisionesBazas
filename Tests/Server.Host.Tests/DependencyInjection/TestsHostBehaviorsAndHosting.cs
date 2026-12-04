using System;
using System.IO;
using System.Reflection;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;

using Application.Ports;
using Host;
using Host.DependencyInjection;
using Infrastructure.Email;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Host.Tests.DependencyInjection
{
    [TestFixture]
    public sealed class TestsHostBehaviorsAndHosting
    {
        private const string SmtpConfigFileName = "smtp.config";
        private const string SmtpSecretFileName = "smtp-secret.bin";
        private const string MalformedXmlContent = "<smtp";
        private const string InvalidRootXmlContent = "<wrong />";
        private const string ValidRootXmlContent =
            "<smtp username=\"sender@example.com\" senderAddress=\"sender@example.com\" />";
        private const string LoadMailOptionsMethodName = "LoadMailOptions";
        private const string ProfileImageServiceTypeName = "Host.ProfileImageHosting";
        private const string AccountCredentialHostingTypeName = "Host.AccountCredentialHosting";
        private const string CreateStorageMethodName = "CreateStorage";

        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const int CorruptedSecretByteCount = 16;

        private string _tempDirectory;
        private ILoggerFactory _loggerFactory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "TTM_HostTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
            _loggerFactory = Substitute.For<ILoggerFactory>();
            _loggerFactory.CreateLogger<SmtpTransactionalEmailSender>().Returns(NullLoggerService.Instance);
            _loggerFactory.CreateLogger<global::Infrastructure.ProfileImages.FileProfileImageStorage>()
                .Returns(NullLoggerService.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, true);
            }
        }

        [Test]
        public void DependencyInjectionServiceBehavior_ValidateAndAddBindingParameters_DoNotThrow()
        {
            IInstanceProvider provider = Substitute.For<IInstanceProvider>();
            DependencyInjectionServiceBehavior behavior = new DependencyInjectionServiceBehavior(provider);

            behavior.Validate(null, null);
            behavior.AddBindingParameters(null, null, null, null);

            Assert.That(behavior, Is.Not.Null);
        }

        [Test]
        public void DependencyInjectionServiceBehavior_ApplyDispatchBehavior_AssignsInstanceProviderToServiceHost()
        {
            IInstanceProvider provider = Substitute.For<IInstanceProvider>();
            DependencyInjectionServiceBehavior behavior = new DependencyInjectionServiceBehavior(provider);
            using (ServiceHost host = new ServiceHost(typeof(SampleContractService)))
            {
                host.AddServiceEndpoint(
                    typeof(ISampleContract),
                    new NetNamedPipeBinding(),
                    "net.pipe://localhost/ttm-di-test-" + Guid.NewGuid().ToString("N"));
                host.Description.Behaviors.Add(behavior);
                host.Open();

                ChannelDispatcher dispatcher = (ChannelDispatcher)host.ChannelDispatchers[ZeroCount];
                IInstanceProvider assigned = dispatcher.Endpoints[ZeroCount].DispatchRuntime.InstanceProvider;

                Assert.That(assigned, Is.SameAs(provider));
            }
        }

        [Test]
        public void AccountCredentialHosting_LoadMailOptionsWithMalformedXml_ReturnsUnconfiguredOptions()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), MalformedXmlContent);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), new byte[CorruptedSecretByteCount]);

            SmtpDeliveryOptions options = InvokeLoadMailOptions(_tempDirectory);

            Assert.That(options.IsConfigured, Is.False);
        }

        [Test]
        public void AccountCredentialHosting_LoadMailOptionsWithInvalidRootElement_ReturnsUnconfiguredOptions()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), InvalidRootXmlContent);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), new byte[CorruptedSecretByteCount]);

            SmtpDeliveryOptions options = InvokeLoadMailOptions(_tempDirectory);

            Assert.That(options.IsConfigured, Is.False);
        }

        [Test]
        public void AccountCredentialHosting_LoadMailOptionsWithCorruptedSecret_ReturnsUnconfiguredOptions()
        {
            File.WriteAllText(Path.Combine(_tempDirectory, SmtpConfigFileName), ValidRootXmlContent);
            File.WriteAllBytes(Path.Combine(_tempDirectory, SmtpSecretFileName), new byte[CorruptedSecretByteCount]);

            SmtpDeliveryOptions options = InvokeLoadMailOptions(_tempDirectory);

            Assert.That(options.IsConfigured, Is.False);
        }

        [Test]
        public void ProfileImageHosting_CreateStorage_ReturnsFileProfileImageStorageInstance()
        {
            Type hostingType = typeof(DependencyInjectionServiceBehavior).Assembly
                .GetType(ProfileImageServiceTypeName, true);
            MethodInfo createStorage = hostingType.GetMethod(
                CreateStorageMethodName, BindingFlags.Static | BindingFlags.NonPublic);

            IProfileImageStorage storage = (IProfileImageStorage)createStorage.Invoke(
                null, new object[] { _loggerFactory });

            Assert.That(storage, Is.Not.Null);
        }

        private SmtpDeliveryOptions InvokeLoadMailOptions(string directory)
        {
            Type hostingType = typeof(DependencyInjectionServiceBehavior).Assembly
                .GetType(AccountCredentialHostingTypeName, true);
            MethodInfo loadMethod = hostingType.GetMethod(
                LoadMailOptionsMethodName, BindingFlags.Static | BindingFlags.NonPublic);

            return (SmtpDeliveryOptions)loadMethod.Invoke(null, new object[] { directory, _loggerFactory });
        }

        [ServiceContract]
        private interface ISampleContract
        {
            [OperationContract]
            void Ping();
        }

        private sealed class SampleContractService : ISampleContract
        {
            public void Ping()
            {
            }
        }
    }
}
