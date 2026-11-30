using System;
using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using Application.Models;
using Application.Ports;
using Model.PlayerProfileService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.ViewModels;

namespace Server.Application.Tests.PlayerProfiles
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

        [TestCase(PlayerProfileFailureReason.AccessDenied)]
        [TestCase(PlayerProfileFailureReason.ProfileNotFound)]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable)]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task ReloadFailure_RemovesPreviousProfileAndPhoto(PlayerProfileFailureReason reason)
        {
            var client = Substitute.For<IPlayerProfileClient>();
            var cache = CreateCache();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task.FromResult(
                new PlayerProfileClientResult { PublicProfile = new PublicPlayerProfileDetails
                { ProfileOwnerUserId = 7, Username = "FixturePlayer" } }));
            using (var model = new PlayerProfileViewModel(client, cache,
                new PublicPlayerProfileLookup { ProfileOwnerUserId = 7 }))
            {
                await model.LoadPublicProfileAsync();
                Assert.That(model.ProfileDetails, Is.Not.Null);
                client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(Task.FromResult(
                    new PlayerProfileClientResult { FailureReason = reason }));
                await model.LoadPublicProfileAsync();
                Assert.That(model.ProfileDetails, Is.Null);
                Assert.That(model.ProfileImage, Is.Null);
                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Profile_Error_" + reason));
                Assert.That(model.ReloadProfileCommand.CanExecute(null), Is.True);
                cache.Received(1).UnregisterPlayer(7);
            }
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task CloseWhileLoading_DoesNotApplyLateProfileOrRegisterPhoto()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            var client = Substitute.For<IPlayerProfileClient>();
            var cache = CreateCache();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>()).Returns(completion.Task);
            var model = new PlayerProfileViewModel(client, cache,
                new PublicPlayerProfileLookup { ProfileOwnerUserId = 7 });
            Task loading = model.LoadPublicProfileAsync();
            Assert.That(model.ReloadProfileCommand.CanExecute(null), Is.False);
            model.Dispose();
            completion.SetResult(new PlayerProfileClientResult
            {
                PublicProfile = new PublicPlayerProfileDetails { ProfileOwnerUserId = 7 }
            });
            await loading;
            Assert.That(model.ProfileDetails, Is.Null);
            Assert.That(model.ProfileImage, Is.Null);
            cache.DidNotReceive().RegisterPlayer(Arg.Any<int>());
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public async Task EmptyResponse_ShowsUnavailableWithoutCrashing()
        {
            var client = Substitute.For<IPlayerProfileClient>();
            client.GetPublicProfileAsync(Arg.Any<PublicPlayerProfileLookup>())
                .Returns(Task.FromResult<PlayerProfileClientResult>(null));
            using (var model = new PlayerProfileViewModel(client, CreateCache(),
                new PublicPlayerProfileLookup { ProfileOwnerUserId = 7 }))
            {
                await model.LoadPublicProfileAsync();
                Assert.That(model.FeedbackResourceKey, Is.EqualTo("Profile_Error_ProfileUnavailable"));
                Assert.That(model.IsBusy, Is.False);
            }
        }

        [Test]
        public void PublicProfile_GuestOutsideLobby_IsDeniedBeforeReadingData()
        {
            var useCase = Substitute.For<IPlayerProfileUseCase>();
            var service = new PlayerProfileService(useCase, Substitute.For<IAccountAccessPolicy>(),
                Substitute.For<IGuestLobbyProfileAccess>());
            var failure = Assert.Throws<FaultException<Services.DataContracts.PlayerProfileFault>>(() =>
                service.GetPublicProfile(new Services.DataContracts.PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7, GuestViewerUserId = -1,
                    GuestSessionToken = "fixture-token", LobbyCode = "ROOM1"
                }));
            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(Services.DataContracts.PlayerProfileFailureReason.AccessDenied));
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
            var failure = Assert.Throws<FaultException<Services.DataContracts.PlayerProfileFault>>(() =>
                service.GetPublicProfile(new Services.DataContracts.PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7, AccountSessionToken = "fixture-token"
                }));
            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(Services.DataContracts.PlayerProfileFailureReason.ProfileUnavailable));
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

        [TestCase(false)]
        [TestCase(true)]
        public void PublicProfile_ExpiredSessionOrMissingAccount_ReturnsControlledFault(bool sessionAllowed)
        {
            var useCase = Substitute.For<IPlayerProfileUseCase>();
            var access = Substitute.For<IAccountAccessPolicy>();
            access.ResolveAllowedAccountUserId("fixture-token").Returns(sessionAllowed ? 1 : 0);
            var service = new PlayerProfileService(useCase, access, Substitute.For<IGuestLobbyProfileAccess>());
            var failure = Assert.Throws<FaultException<Services.DataContracts.PlayerProfileFault>>(() =>
                service.GetPublicProfile(new Services.DataContracts.PublicPlayerProfileLookup
                {
                    ProfileOwnerUserId = 7, AccountSessionToken = "fixture-token"
                }));
            Assert.That(failure.Detail.FailureReason, Is.EqualTo(sessionAllowed
                ? Services.DataContracts.PlayerProfileFailureReason.ProfileNotFound
                : Services.DataContracts.PlayerProfileFailureReason.AccessDenied));
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void Photo_LoadUnavailable_UsesDefaultImageAndReleasesSubscription()
        {
            var cache = CreateCache();
            cache.LoadProfileImageAsync(7).Returns(Task.FromException<byte[]>(
                new ProfileImageOperationException("ImageConnectionUnavailable")));
            using (var model = new ProfileImageViewModel(7, cache))
            {
                Assert.That(model.ProfileImageBytes, Is.Null);
            }
            cache.Received(1).UnregisterPlayer(7);
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void Photo_CorruptBytes_DecoderReturnsDefaultWithoutThrowing()
        {
            Type converterType = Assembly.Load("View").GetType("View.Converters.ByteArrayToImageSourceConverter", true);
            object converter = Activator.CreateInstance(converterType);
            object image = converterType.GetMethod("Convert").Invoke(converter, new object[]
            {
                new byte[] { 1, 2, 3, 4 }, typeof(object), null, System.Globalization.CultureInfo.InvariantCulture
            });
            Assert.That(image, Is.Null);
        }

        private static IProfileImageCache CreateCache()
        {
            var cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(Arg.Any<int>()).Returns(Task.FromResult<byte[]>(null));
            return cache;
        }
    }
}
