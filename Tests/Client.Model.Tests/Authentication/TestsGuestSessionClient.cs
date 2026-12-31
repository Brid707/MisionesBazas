using System;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using UserContract = Model.GameServices.User;

namespace Client.Model.Tests.Authentication
{
    [TestFixture]
    public sealed class TestsGuestSessionClient
    {
        private const int GuestUserId = -15;
        private const string GuestToken = "guest-token";

        private IGuestSessionChannel _channel;
        private GuestSessionClient _client;

        [SetUp]
        public void SetUp()
        {
            _channel = Substitute.For<IGuestSessionChannel>();
            _channel.State.Returns(CommunicationState.Opened);
            _client = new GuestSessionClient(Substitute.For<ILoggerService>(), () => _channel);
        }

        [Test]
        public async Task StartGuestSessionAsync_ServerAnswers_ReturnsGuestAsync()
        {
            var issuedGuest = new UserContract { IdUser = GuestUserId, AccountSessionToken = GuestToken };
            _channel.StartGuestSessionAsync().Returns(Task.FromResult(issuedGuest));

            User guest = await _client.StartGuestSessionAsync();

            Assert.That(new object[] { guest.IdUser, guest.AccountSessionToken },
                Is.EqualTo(new object[] { GuestUserId, GuestToken }));
        }

        [Test]
        public async Task StartGuestSessionAsync_ServerIsUnavailable_ReturnsNullAsync()
        {
            ConfigureFailure(new EndpointNotFoundException());

            User guest = await _client.StartGuestSessionAsync();

            Assert.That(guest, Is.Null);
        }

        [Test]
        public async Task StartGuestSessionAsync_ServerRejectsRequest_ReturnsNullAsync()
        {
            ConfigureFailure(new FaultException());

            User guest = await _client.StartGuestSessionAsync();

            Assert.That(guest, Is.Null);
        }

        [Test]
        public async Task StartGuestSessionAsync_RequestTimesOut_ReturnsNullAsync()
        {
            ConfigureFailure(new TimeoutException());

            User guest = await _client.StartGuestSessionAsync();

            Assert.That(guest, Is.Null);
        }

        [Test]
        public async Task StartGuestSessionAsync_ChannelCreationFails_ReturnsNullAsync()
        {
            var client = new GuestSessionClient(Substitute.For<ILoggerService>(),
                () => throw new InvalidOperationException());

            User guest = await client.StartGuestSessionAsync();

            Assert.That(guest, Is.Null);
        }

        [Test]
        public async Task StartGuestSessionAsync_CertificateFailsDuringChannelCreation_ReturnsNullAsync()
        {
            var client = new GuestSessionClient(Substitute.For<ILoggerService>(),
                () => throw new CryptographicException());

            User guest = await client.StartGuestSessionAsync();

            Assert.That(guest, Is.Null);
        }

        [Test]
        public async Task StartGuestSessionAsync_ServerAnswers_ClosesChannelAsync()
        {
            _channel.StartGuestSessionAsync().Returns(Task.FromResult(new UserContract()));

            await _client.StartGuestSessionAsync();

            Assert.That(() => _channel.Received().Close(), Throws.Nothing);
        }

        [Test]
        public async Task StartGuestSessionAsync_ChannelFaults_AbortsChannelAsync()
        {
            _channel.State.Returns(CommunicationState.Faulted);
            ConfigureFailure(new CommunicationException());

            await _client.StartGuestSessionAsync();

            Assert.That(() => _channel.Received().Abort(), Throws.Nothing);
        }

        private void ConfigureFailure(Exception failure)
        {
            _channel.StartGuestSessionAsync().Returns(Task.FromException<UserContract>(failure));
        }
    }
}
