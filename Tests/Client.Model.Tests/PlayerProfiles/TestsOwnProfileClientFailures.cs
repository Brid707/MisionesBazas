using System;
using System.Configuration;
using System.Linq;
using System.Runtime.Serialization;
using System.Security.Authentication;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ProfileContract = Model.PlayerProfileService.PlayerProfileDetails;
using ProfileFault = Model.PlayerProfileService.PlayerProfileFault;
using ProfileService = Model.PlayerProfileService.IPlayerProfileService;
using UpdateContract = Model.PlayerProfileService.ProfileBiographyUpdate;

namespace Client.Model.Tests.PlayerProfiles
{
    /// <summary>Exercises the real adapter with isolated channels, without opening a network connection.</summary>
    [TestFixture]
    public sealed class TestsOwnProfileClientFailures
    {
        private const string SessionToken = "fixture-profile-session";
        private ProfileService _service;
        private IClientChannel _channel;
        private IPlayerProfileChannelFactory _factoryProvider;
        private SimulatedFactory _factory;
        private PlayerProfileClient _client;

        [SetUp]
        public void SetUp()
        {
            _service = Substitute.For<ProfileService, IClientChannel>();
            _channel = (IClientChannel)_service;
            _channel.State.Returns(CommunicationState.Opened);
            _factory = new SimulatedFactory(_service);
            _factoryProvider = Substitute.For<IPlayerProfileChannelFactory>();
            _factoryProvider.CreateChannelFactory().Returns(_factory);
            _client = new PlayerProfileClient(Substitute.For<ILoggerService>(), _factoryProvider);
        }

        [Test]
        public async Task GetOwnProfileAsync_NullProfile_ReturnsUnavailableAsync()
        {
            _service.GetOwnProfile(SessionToken).Returns((ProfileContract)null);

            PlayerProfileClientResult result = await _client.GetOwnProfileAsync(SessionToken);

            Assert.That(result.FailureReason, Is.EqualTo(PlayerProfileFailureReason.ProfileUnavailable));
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_ChannelOpeningTimesOut_IsNotUnconfirmedAsync()
        {
            _channel.When(channel => channel.Open()).Do(_ => throw new TimeoutException());

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSaveUnconfirmed, Is.False);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_RequestTimesOut_IsUnconfirmedAsync()
        {
            _service.When(service => service.UpdateOwnBiography(Arg.Any<UpdateContract>()))
                .Do(_ => throw new TimeoutException());

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSaveUnconfirmed, Is.True);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_NullResponse_IsUnconfirmedAsync()
        {
            _service.UpdateOwnBiography(Arg.Any<UpdateContract>()).Returns((string)null);

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSaveUnconfirmed, Is.True);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_EmptyBiography_ConfirmsSuccessAsync()
        {
            _service.UpdateOwnBiography(Arg.Any<UpdateContract>()).Returns(string.Empty);

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSuccessful, Is.True);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_MissingFaultDetail_IsUnconfirmedAsync()
        {
            _service.When(service => service.UpdateOwnBiography(Arg.Any<UpdateContract>()))
                .Do(_ => throw new FaultException<ProfileFault>(null, new FaultReason("fixture-fault")));

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSaveUnconfirmed, Is.True);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_ConfigurationFailure_IsNotUnconfirmedAsync()
        {
            _factoryProvider.When(provider => provider.CreateChannelFactory())
                .Do(_ => throw new ConfigurationErrorsException());

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSaveUnconfirmed, Is.False);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_SerializationFailure_IsUnconfirmedAsync()
        {
            _service.When(service => service.UpdateOwnBiography(Arg.Any<UpdateContract>()))
                .Do(_ => throw new SerializationException());

            PlayerProfileClientResult result = await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(result.IsSaveUnconfirmed, Is.True);
        }

        [Test]
        public async Task UpdateOwnBiographyAsync_Timeout_DoesNotResubmitAsync()
        {
            _service.When(service => service.UpdateOwnBiography(Arg.Any<UpdateContract>()))
                .Do(_ => throw new TimeoutException());

            await _client.UpdateOwnBiographyAsync(CreateUpdate());

            Assert.That(_service.ReceivedCalls().Count(call => call.GetMethodInfo().Name ==
                nameof(ProfileService.UpdateOwnBiography)), Is.EqualTo(1));
        }

        private static ProfileBiographyUpdate CreateUpdate()
        {
            return new ProfileBiographyUpdate
            {
                AccountSessionToken = SessionToken,
                Biography = "fixture-biography"
            };
        }

        private sealed class SimulatedFactory : ChannelFactory<ProfileService>
        {
            private readonly ProfileService _service;

            internal SimulatedFactory(ProfileService service) : base(CreateBinding(),
                new EndpointAddress("net.tcp://localhost:8090/PlayerProfileService"))
            {
                _service = service;
            }

            public override ProfileService CreateChannel(EndpointAddress address, Uri via)
            {
                return _service;
            }

            protected override void OnOpen(TimeSpan timeout)
            {
                // Simulated channels exercise adapter boundaries without contacting the local server.
            }

            protected override void OnClose(TimeSpan timeout)
            {
            }

            protected override void OnAbort()
            {
            }

            private static NetTcpBinding CreateBinding()
            {
                var binding = new NetTcpBinding(SecurityMode.Transport);
                binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Certificate;
                binding.Security.Transport.SslProtocols = SslProtocols.Tls12;
                return binding;
            }
        }
    }
}
