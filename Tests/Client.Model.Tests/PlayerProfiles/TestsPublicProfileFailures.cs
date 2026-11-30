using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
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
        public void PublicRead_TransportFailure_NeverReportsUnconfirmedSave(string kind, string feedback)
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            Exception failure = kind == "timeout" ? (Exception)new TimeoutException()
                : kind == "configuration" ? new ConfigurationErrorsException() : new CommunicationException();
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var result = (PlayerProfileClientResult)translate.Invoke(client, new object[] { failure, false, false });
            Assert.That(result.IsSuccessful, Is.False);
            Assert.That(result.IsSaveUnconfirmed, Is.False);
            Assert.That(result.FeedbackResourceKey, Is.EqualTo(feedback));
        }

        [Test]
        public void MissingEndpointConfiguration_IsNotReportedAsUnconfirmedWrite()
        {
            var client = new PlayerProfileClient(Substitute.For<ILoggerService>());
            MethodInfo translate = typeof(PlayerProfileClient).GetMethod("CreateConnectionFailure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var result = (PlayerProfileClientResult)translate.Invoke(client,
                new object[] { new InvalidOperationException(), true, false });
            Assert.That(result.FeedbackResourceKey, Is.EqualTo("Profile_ClientConfigurationInvalid"));
            Assert.That(result.IsSaveUnconfirmed, Is.False);
        }

        [Test]
        public async Task Photo_InvalidEndpoint_ReturnsControlledImageFailure()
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
                Assert.That(failure, Is.Not.Null);
                Assert.That(failure.InnerException, Is.Not.Null);
            }
        }
    }
}
