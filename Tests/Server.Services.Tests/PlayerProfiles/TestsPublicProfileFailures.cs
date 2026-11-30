using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsPublicProfileFailures
    {
        [Test]
        public void PublicProfile_GuestOutsideLobby_IsDeniedBeforeReadingData()
        {
            var useCase = Substitute.For<IPlayerProfileUseCase>();
            var service = new PlayerProfileService(useCase, Substitute.For<IAccountAccessPolicy>(),
                Substitute.For<IGuestLobbyProfileAccess>());
            var failure = Assert.Throws<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() =>
                service.GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7, GuestViewerUserId = -1,
                    GuestSessionToken = "fixture-token", LobbyCode = "ROOM1"
                }));
            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(global::Services.DataContracts.PlayerProfileFailureReason.AccessDenied));
            useCase.DidNotReceive().GetPublicProfile(Arg.Any<int>(), Arg.Any<string>());
        }

        [Test]
        public void PublicProfile_DatabaseUnavailable_ReturnsDeclaredFault()
        {
            var useCase = Substitute.For<IPlayerProfileUseCase>();
            useCase.GetPublicProfile(7, Arg.Any<string>()).Returns(_ => throw new PlayerProfileUnavailableException());
            var access = Substitute.For<IAccountAccessPolicy>();
            access.ResolveAllowedAccountUserId("fixture-token").Returns(1);
            var service = new PlayerProfileService(useCase, access, Substitute.For<IGuestLobbyProfileAccess>());
            var failure = Assert.Throws<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() =>
                service.GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7, AccountSessionToken = "fixture-token"
                }));
            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(global::Services.DataContracts.PlayerProfileFailureReason.ProfileUnavailable));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PublicProfile_ExpiredSessionOrMissingAccount_ReturnsControlledFault(bool sessionAllowed)
        {
            var useCase = Substitute.For<IPlayerProfileUseCase>();
            var access = Substitute.For<IAccountAccessPolicy>();
            access.ResolveAllowedAccountUserId("fixture-token").Returns(sessionAllowed ? 1 : 0);
            var service = new PlayerProfileService(useCase, access, Substitute.For<IGuestLobbyProfileAccess>());
            var failure = Assert.Throws<FaultException<global::Services.DataContracts.PlayerProfileFault>>(() =>
                service.GetPublicProfile(new global::Services.DataContracts.PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7, AccountSessionToken = "fixture-token"
                }));
            Assert.That(failure.Detail.FailureReason, Is.EqualTo(sessionAllowed
                ? global::Services.DataContracts.PlayerProfileFailureReason.ProfileNotFound
                : global::Services.DataContracts.PlayerProfileFailureReason.AccessDenied));
        }
    }
}
