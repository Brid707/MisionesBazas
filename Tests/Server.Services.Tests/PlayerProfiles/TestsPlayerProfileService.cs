using System;
using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsPlayerProfileService
    {
        [Test]
        public void GetExperienceLeaderboard_RankedPlayer_TransmitsPhotoOwnerIdentifier()
        {
            IPlayerProfileUseCase useCase = Substitute.For<IPlayerProfileUseCase>();
            useCase.GetExperienceLeaderboard(20).Returns(new[]
            {
                new PlayerLevelRankingEntry
                {
                    IdUser = 7,
                    Username = "FixturePlayer"
                }
            });
            var service = new PlayerProfileService(useCase, Substitute.For<IAccountAccessPolicy>(),
                Substitute.For<IGuestLobbyProfileAccess>());

            global::Services.DataContracts.PlayerLeaderboardEntry[] rankings = service.GetExperienceLeaderboard(20);

            Assert.That(rankings[0].ProfileOwnerUserId, Is.EqualTo(7));
        }

        [Test]
        public void GetPublicProfile_GuestOutsideLobby_ReturnsAccessDenied()
        {
            IPlayerProfileUseCase useCase = Substitute.For<IPlayerProfileUseCase>();
            var service = new PlayerProfileService(useCase, Substitute.For<IAccountAccessPolicy>(),
                Substitute.For<IGuestLobbyProfileAccess>());

            FaultException<global::Services.DataContracts.PlayerProfileFault> failure = ExceptionCapture
                .Capture<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() => service
                .GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = 7,
                GuestViewerUserId = -1,
                GuestSessionToken = "fixture-token",
                LobbyCode = "ROOM1"
            }));

            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(global::Services.DataContracts.PlayerProfileFailureReason.AccessDenied));
        }

        [Test]
        public void GetPublicProfile_GuestOutsideLobby_DoesNotReadProfile()
        {
            IPlayerProfileUseCase useCase = Substitute.For<IPlayerProfileUseCase>();
            var service = new PlayerProfileService(useCase, Substitute.For<IAccountAccessPolicy>(),
                Substitute.For<IGuestLobbyProfileAccess>());

            FaultException<global::Services.DataContracts.PlayerProfileFault> failure = ExceptionCapture
                .Capture<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() => service
                .GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = 7,
                GuestViewerUserId = -1,
                GuestSessionToken = "fixture-token",
                LobbyCode = "ROOM1"
            }));

            Assert.That(useCase.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void PublicProfile_DatabaseUnavailable_ReturnsDeclaredFault()
        {
            IPlayerProfileUseCase useCase = Substitute.For<IPlayerProfileUseCase>();
            useCase.GetPublicProfile(7, Arg.Any<string>()).Returns(_ => throw new PlayerProfileUnavailableException());
            IAccountAccessPolicy access = Substitute.For<IAccountAccessPolicy>();
            access.ResolveAllowedAccountUserId("fixture-token").Returns(1);
            var service = new PlayerProfileService(useCase, access, Substitute.For<IGuestLobbyProfileAccess>());

            FaultException<global::Services.DataContracts.PlayerProfileFault> failure = ExceptionCapture
                .Capture<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() => service
                .GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = 7,
                AccountSessionToken = "fixture-token"
            }));

            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(global::Services.DataContracts.PlayerProfileFailureReason.ProfileUnavailable));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PublicProfile_ExpiredSessionOrMissingAccount_ReturnsControlledFault(bool isSessionAllowed)
        {
            IPlayerProfileUseCase useCase = Substitute.For<IPlayerProfileUseCase>();
            IAccountAccessPolicy access = Substitute.For<IAccountAccessPolicy>();
            access.ResolveAllowedAccountUserId("fixture-token").Returns(isSessionAllowed ? 1 : 0);
            var service = new PlayerProfileService(useCase, access, Substitute.For<IGuestLobbyProfileAccess>());

            FaultException<global::Services.DataContracts.PlayerProfileFault> failure = ExceptionCapture
                .Capture<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() => service
                .GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = 7,
                AccountSessionToken = "fixture-token"
            }));

            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(isSessionAllowed ? global::Services.DataContracts.PlayerProfileFailureReason
                .ProfileNotFound : global::Services.DataContracts.PlayerProfileFailureReason.AccessDenied));
        }
    }
}
