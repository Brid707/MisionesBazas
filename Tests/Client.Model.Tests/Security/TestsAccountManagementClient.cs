using System.Reflection;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Security
{
    [TestFixture]
    public sealed class TestsAccountManagementClient
    {
        private const string SampleUsername = "player";
        private const string SampleEmail = "p@example.com";
        private const string SamplePasswordHash = "hash";

        [Test]
        public async Task RegisterUserAsync_MissingConfig_LeavesChannelFactoryNullAsync()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            object channelFactory;
            using (var client = new AccountManagementClient(logger))
            {
                await client.RegisterUserAsync(SampleUsername, SampleEmail, SamplePasswordHash);

                FieldInfo factoryField = typeof(AccountManagementClient).GetField("_channelFactory",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                channelFactory = factoryField.GetValue(client);
            }

            Assert.That(channelFactory, Is.Null);
        }

        [Test]
        public async Task RegisterUserAsync_MissingConfig_ReturnsNullAsync()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            AccountRegistrationResult result;
            using (var client = new AccountManagementClient(logger))
            {
                result = await client.RegisterUserAsync(SampleUsername, SampleEmail, SamplePasswordHash);
            }

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task RegisterUserAsync_MissingConfig_ReportsConnectionFailedAsync()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            AuthenticationErrorType? reportedError = null;
            using (var client = new AccountManagementClient(logger))
            {
                client.ConnectionErrorOccurred += (_, args) => reportedError = args.ErrorType;

                await client.RegisterUserAsync(SampleUsername, SampleEmail, SamplePasswordHash);
            }

            Assert.That(reportedError, Is.EqualTo(AuthenticationErrorType.ConnectionFailed));
        }
    }
}
