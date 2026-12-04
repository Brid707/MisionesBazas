using System;
using System.ServiceModel;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;
using TestSupport;

namespace Server.Services.Tests.PlayerProfiles
{
    [TestFixture]
    public sealed class TestsPlayerProfileServiceExtended
    {
        private const string ValidSessionToken = "valid-session-token";
        private const string GuestSessionToken = "guest-session-token";
        private const string WhitespaceToken = "   ";
        private const string LobbyCode = "PRF01";
        private const string OwnerUsername = "Alice";
        private const string OwnerEmail = "alice@example.com";
        private const string OwnerBiography = "Mission commander";
        private const string TopPlayerUsername = "TopCommander";
        private const string DatabaseUnavailableMessage = "Database unavailable";

        private const int OwnerUserId = 7;
        private const int ViewerUserId = 1;
        private const int GuestViewerId = -2;
        private const int SampleTotalXp = 250;
        private const int SampleLevel = 3;
        private const int LeaderboardLimit = 5;
        private const int TopTotalXp = 500;
        private const int TopLevel = 5;
        private const int TopXpInLevel = 50;
        private const int TopRemainingXp = 100;
        private const int FirstPosition = 1;
        private const int ZeroIndex = 0;

        private IPlayerProfileUseCase _useCase;
        private IAccountAccessPolicy _accessPolicy;
        private IGuestLobbyProfileAccess _guestAccess;
        private PlayerProfileService _service;

        [SetUp]
        public void SetUp()
        {
            _useCase = Substitute.For<IPlayerProfileUseCase>();
            _accessPolicy = Substitute.For<IAccountAccessPolicy>();
            _guestAccess = Substitute.For<IGuestLobbyProfileAccess>();
            _accessPolicy.ResolveAllowedAccountUserId(ValidSessionToken).Returns(OwnerUserId);
            _service = new PlayerProfileService(_useCase, _accessPolicy, _guestAccess);
        }

        [Test]
        public void GetOwnProfile_ValidSession_ReturnsMappedProfileDetails()
        {
            _useCase.GetOwnProfile(OwnerUserId).Returns(new OwnPlayerProfile
            {
                Username = OwnerUsername,
                Email = OwnerEmail,
                AccountCreatedAtUtc = DateTime.UtcNow,
                Biography = OwnerBiography,
                TotalXp = SampleTotalXp,
                Level = SampleLevel
            });

            PlayerProfileDetails details = _service.GetOwnProfile(ValidSessionToken);
            bool matchesProfile = details.Username == OwnerUsername &&
                details.Email == OwnerEmail &&
                details.Level == SampleLevel;

            Assert.That(matchesProfile, Is.True);
        }

        [Test]
        public void GetOwnProfile_WhitespaceToken_ThrowsAccessDeniedFault()
        {
            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.GetOwnProfile(WhitespaceToken));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.AccessDenied));
        }

        [Test]
        public void GetOwnProfile_MissingProfile_ThrowsProfileNotFoundFault()
        {
            _useCase.GetOwnProfile(OwnerUserId).Returns((OwnPlayerProfile)null);

            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.GetOwnProfile(ValidSessionToken));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.ProfileNotFound));
        }

        [Test]
        public void GetOwnProfile_InvalidOperationException_ThrowsProfileUnavailableFault()
        {
            _useCase.GetOwnProfile(OwnerUserId)
                .Returns(_ => throw new InvalidOperationException(DatabaseUnavailableMessage));

            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.GetOwnProfile(ValidSessionToken));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.ProfileUnavailable));
        }

        [Test]
        public void GetPublicProfile_AuthenticatedViewer_ReturnsMappedPublicProfile()
        {
            _accessPolicy.ResolveAllowedAccountUserId(ValidSessionToken).Returns(ViewerUserId);
            _useCase.GetPublicProfile(OwnerUserId, Arg.Any<string>()).Returns(CreatePublicProfile());

            PublicPlayerProfileDetails details = _service.GetPublicProfile(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = OwnerUserId,
                AccountSessionToken = ValidSessionToken
            });

            Assert.That(details.Username, Is.EqualTo(OwnerUsername));
        }

        [Test]
        public void GetPublicProfile_AuthorizedGuestInSameLobby_ReturnsMappedPublicProfile()
        {
            _guestAccess.CanViewProfile(Arg.Any<GuestLobbyProfileAccessRequest>()).Returns(true);
            _useCase.GetPublicProfile(OwnerUserId, Arg.Any<string>()).Returns(CreatePublicProfile());

            PublicPlayerProfileDetails details = _service.GetPublicProfile(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = OwnerUserId,
                GuestViewerUserId = GuestViewerId,
                GuestSessionToken = GuestSessionToken,
                LobbyCode = LobbyCode
            });

            Assert.That(details.ProfileOwnerUserId, Is.EqualTo(OwnerUserId));
        }

        [Test]
        public void GetPublicProfile_NullLookup_ThrowsProfileNotFoundFault()
        {
            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.GetPublicProfile(null));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.ProfileNotFound));
        }

        [Test]
        public void UpdateOwnBiography_ValidUpdate_ReturnsSavedBiography()
        {
            _useCase.UpdateOwnBiography(OwnerUserId, OwnerBiography).Returns(OwnerBiography);

            string savedBiography = _service.UpdateOwnBiography(new ProfileBiographyUpdate
            {
                AccountSessionToken = ValidSessionToken,
                Biography = OwnerBiography
            });

            Assert.That(savedBiography, Is.EqualTo(OwnerBiography));
        }

        [Test]
        public void UpdateOwnBiography_NullUpdate_ThrowsInvalidBiographyFault()
        {
            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.UpdateOwnBiography(null));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.InvalidBiography));
        }

        [Test]
        public void UpdateOwnBiography_MissingAccount_ThrowsProfileNotFoundFault()
        {
            _useCase.UpdateOwnBiography(OwnerUserId, OwnerBiography).Returns((string)null);

            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.UpdateOwnBiography(new ProfileBiographyUpdate
                {
                    AccountSessionToken = ValidSessionToken,
                    Biography = OwnerBiography
                }));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.ProfileNotFound));
        }

        [Test]
        public void GetExperienceLeaderboard_EntriesAvailable_ReturnsPositionedLeaderboard()
        {
            _useCase.GetExperienceLeaderboard(LeaderboardLimit).Returns(new[]
            {
                new PlayerLevelRankingEntry
                {
                    Username = TopPlayerUsername,
                    TotalXp = TopTotalXp,
                    Level = TopLevel,
                    XpInLevel = TopXpInLevel,
                    RemainingXp = TopRemainingXp
                }
            });

            PlayerLeaderboardEntry[] leaderboard = _service.GetExperienceLeaderboard(LeaderboardLimit);
            bool matchesEntry = leaderboard.Length == FirstPosition &&
                leaderboard[ZeroIndex].Position == FirstPosition &&
                leaderboard[ZeroIndex].Username == TopPlayerUsername;

            Assert.That(matchesEntry, Is.True);
        }

        private static PublicPlayerProfile CreatePublicProfile()
        {
            return new PublicPlayerProfile
            {
                ProfileOwnerUserId = OwnerUserId,
                Username = OwnerUsername,
                Biography = OwnerBiography,
                AccountCreatedAtUtc = DateTime.UtcNow,
                TotalXp = SampleTotalXp,
                Level = SampleLevel
            };
        }
    }
}
