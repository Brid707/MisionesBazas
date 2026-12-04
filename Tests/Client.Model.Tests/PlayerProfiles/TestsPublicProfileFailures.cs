using System;
using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;

using Model.PlayerProfileService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests
{
    [TestFixture]
    public sealed class TestsPublicProfileFailures
    {
        [TestCase("connection", "Profile_ConnectionFailed")]
        [TestCase("timeout", "Profile_ConnectionTimeout")]
        [TestCase("configuration", "Profile_ClientConfigurationInvalid")]
        public void CreateConnectionFailure_PublicRead_ReportsFailure(string kind, string feedback)
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            Exception failure = CreateTransportFailure(kind);
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var result = (PlayerProfileClientResult)translate.Invoke(client, new object[] { failure, false, false });

            Assert.That(result.IsSuccessful, Is.False);
        }

        [TestCase("connection", "Profile_ConnectionFailed")]
        [TestCase("timeout", "Profile_ConnectionTimeout")]
        [TestCase("configuration", "Profile_ClientConfigurationInvalid")]
        public void CreateConnectionFailure_PublicRead_DoesNotReportUnconfirmedSave(string kind, string feedback)
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            Exception failure = CreateTransportFailure(kind);
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var result = (PlayerProfileClientResult)translate.Invoke(client, new object[] { failure, false, false });

            Assert.That(result.IsSaveUnconfirmed, Is.False);
        }

        [TestCase("connection", PlayerProfileTransportErrorKind.ConnectionFailed)]
        [TestCase("timeout", PlayerProfileTransportErrorKind.ConnectionTimeout)]
        [TestCase("configuration", PlayerProfileTransportErrorKind.ClientConfigurationInvalid)]
        public void CreateConnectionFailure_PublicRead_UsesExpectedFeedback(string kind,
            PlayerProfileTransportErrorKind expectedErrorKind)
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            Exception failure = CreateTransportFailure(kind);
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var result = (PlayerProfileClientResult)translate.Invoke(client, new object[] { failure, false, false });

            Assert.That(result.TransportErrorKind, Is.EqualTo(expectedErrorKind));
        }

        [Test]
        public void CreateConnectionFailure_MissingConfiguration_ReportsConfigurationError()
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var result = (PlayerProfileClientResult)translate.Invoke(client,
                new object[] { new InvalidOperationException(), true, false });

            Assert.That(result.TransportErrorKind,
                Is.EqualTo(PlayerProfileTransportErrorKind.ClientConfigurationInvalid));
        }

        [Test]
        public void CreateConnectionFailure_MissingConfiguration_DoesNotReportUnconfirmedWrite()
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);

            var result = (PlayerProfileClientResult)translate.Invoke(client,
                new object[] { new InvalidOperationException(), true, false });

            Assert.That(result.IsSaveUnconfirmed, Is.False);
        }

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

        private static Exception CreateTransportFailure(string failureKind)
        {
            Exception failure;
            switch (failureKind)
            {
                case "timeout":
                    failure = new TimeoutException();
                    break;
                case "configuration":
                    failure = new ConfigurationErrorsException();
                    break;
                default:
                    failure = new CommunicationException();
                    break;
            }

            return failure;
        }
    }
}
