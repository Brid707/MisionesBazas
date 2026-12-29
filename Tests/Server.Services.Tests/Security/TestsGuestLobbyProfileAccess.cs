using System.Collections.Generic;
using System.ServiceModel;
using Application.Models;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.Security;
using Services.Services;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsGuestLobbyProfileAccess
    {
        private const string LobbyCode = "GST11";
        private const string GuestToken = "guest-token";
        private const string UnknownToken = "unknown-guest-token";
        private const int GuestUserId = -15;
        private const int ProfileOwnerUserId = 401;

        private ILobbyCallbackRegistry _callbackRegistry;
        private GuestLobbyProfileAccess _profileAccess;

        [SetUp]
        public void SetUp()
        {
            IGuestParticipantCredentialRegistry credentialRegistry =
                Substitute.For<IGuestParticipantCredentialRegistry>();
            credentialRegistry.ResolveGuestUserId(GuestToken).Returns(GuestUserId);
            _callbackRegistry = Substitute.For<ILobbyCallbackRegistry>();
            _profileAccess = new GuestLobbyProfileAccess(_callbackRegistry, credentialRegistry);
        }

        [Test]
        public void CanViewProfile_BothChannelsOpenedInSameLobby_ReturnsTrue()
        {
            ConfigureParticipants(CreateParticipant(GuestUserId, CommunicationState.Opened),
                CreateParticipant(ProfileOwnerUserId, CommunicationState.Opened));

            bool canView = _profileAccess.CanViewProfile(CreateAccessRequest(GuestToken));

            Assert.That(canView, Is.True);
        }

        [Test]
        public void CanViewProfile_UnknownToken_ReturnsFalse()
        {
            ConfigureParticipants(CreateParticipant(GuestUserId, CommunicationState.Opened),
                CreateParticipant(ProfileOwnerUserId, CommunicationState.Opened));

            bool canView = _profileAccess.CanViewProfile(CreateAccessRequest(UnknownToken));

            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewProfile_ProfileOwnerMissingFromLobby_ReturnsFalse()
        {
            ConfigureParticipants(CreateParticipant(GuestUserId, CommunicationState.Opened));

            bool canView = _profileAccess.CanViewProfile(CreateAccessRequest(GuestToken));

            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewProfile_ViewerMissingFromLobby_ReturnsFalse()
        {
            ConfigureParticipants(CreateParticipant(ProfileOwnerUserId, CommunicationState.Opened));

            bool canView = _profileAccess.CanViewProfile(CreateAccessRequest(GuestToken));

            Assert.That(canView, Is.False);
        }

        [TestCase(CommunicationState.Faulted, CommunicationState.Opened)]
        [TestCase(CommunicationState.Opened, CommunicationState.Closed)]
        public void CanViewProfile_OneChannelNotOpened_ReturnsFalse(CommunicationState viewerState,
            CommunicationState ownerState)
        {
            ConfigureParticipants(CreateParticipant(GuestUserId, viewerState),
                CreateParticipant(ProfileOwnerUserId, ownerState));

            bool canView = _profileAccess.CanViewProfile(CreateAccessRequest(GuestToken));

            Assert.That(canView, Is.False);
        }

        private void ConfigureParticipants(params KeyValuePair<int, ILobbyCallback>[] participants)
        {
            _callbackRegistry.GetRoomCallbacks(LobbyCode).Returns(participants);
        }

        private static KeyValuePair<int, ILobbyCallback> CreateParticipant(int participantUserId,
            CommunicationState channelState)
        {
            ILobbyCallback callback = Substitute.For<ILobbyCallback, ICommunicationObject>();
            ((ICommunicationObject)callback).State.Returns(channelState);

            return new KeyValuePair<int, ILobbyCallback>(participantUserId, callback);
        }

        private static GuestLobbyProfileAccessRequest CreateAccessRequest(string guestSessionToken)
        {
            return new GuestLobbyProfileAccessRequest
            {
                LobbyCode = LobbyCode,
                GuestSessionToken = guestSessionToken,
                ProfileOwnerUserId = ProfileOwnerUserId
            };
        }
    }
}
