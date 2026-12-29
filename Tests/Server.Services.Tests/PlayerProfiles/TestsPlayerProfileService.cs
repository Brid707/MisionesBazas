using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;

namespace Server.Services.Tests.PlayerProfiles
{
    [TestFixture]
    public sealed class TestsPlayerProfileService
    {
        private const int ProfileOwnerUserId = 401;
        private const string LobbyCode = "GST33";
        private const string GuestToken = "guest-token";

        [Test]
        public void GetPublicProfile_GuestTokenWithoutViewerIdentifier_ReturnsProfile()
        {
            IPlayerProfileUseCase profileUseCase = Substitute.For<IPlayerProfileUseCase>();
            profileUseCase.GetPublicProfile(ProfileOwnerUserId, Arg.Any<string>())
                .Returns(new PublicPlayerProfile { ProfileOwnerUserId = ProfileOwnerUserId });
            IGuestLobbyProfileAccess guestAccess = Substitute.For<IGuestLobbyProfileAccess>();
            guestAccess.CanViewProfile(Arg.Any<GuestLobbyProfileAccessRequest>()).Returns(true);
            var service = new PlayerProfileService(profileUseCase, Substitute.For<IAccountAccessPolicy>(),
                guestAccess);

            PublicPlayerProfileDetails profile = service.GetPublicProfile(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = ProfileOwnerUserId,
                GuestSessionToken = GuestToken,
                LobbyCode = LobbyCode
            });

            Assert.That(profile.ProfileOwnerUserId, Is.EqualTo(ProfileOwnerUserId));
        }
    }
}
