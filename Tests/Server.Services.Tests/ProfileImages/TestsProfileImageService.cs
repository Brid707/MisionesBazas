using System;
using System.ServiceModel;
using System.Threading;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using ProfileImages;
using Services.Contracts;
using Services.DataContracts;
using Services.Services;
using Server.Services.Tests.Support;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Services.Tests.ProfileImages
{
    [TestFixture]
    public sealed class TestsProfileImageService
    {
        private const string SessionIdPrefix = "sess-img-";
        private const string OverflowSessionId = "sess-img-overflow";
        private const string StorageFailureDetail = "Image storage unavailable";

        private const int AccountUserId = 42;
        private const int SecondaryOwnerId = 5;
        private const int InvalidGuestOwnerId = -1;
        private const int MaximumSubscriptions = 128;
        private const int WaitSeconds = 5;
        private const int ZeroCount = 0;
        private const int SingleCount = 1;
        private const byte FirstPayloadByte = 1;
        private const byte SecondPayloadByte = 2;
        private const byte ThirdPayloadByte = 3;

        private IProfileImageUseCase _useCase;
        private IAccountAccessPolicy _accessPolicy;
        private ILoggerService _logger;
        private ProfileImageService _service;

        [SetUp]
        public void SetUp()
        {
            _useCase = Substitute.For<IProfileImageUseCase>();
            _accessPolicy = Substitute.For<IAccountAccessPolicy>();
            _logger = Substitute.For<ILoggerService>();
            _service = new ProfileImageService(_useCase, _accessPolicy, _logger);
        }

        [Test]
        public void ChangeOwnProfileImage_ValidUpload_ReturnsMappedReference()
        {
            Guid imageId = Guid.NewGuid();
            byte[] payload = { FirstPayloadByte, SecondPayloadByte, ThirdPayloadByte };
            _accessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>()).Returns(AccountUserId);
            _useCase.ChangeOwnProfileImage(AccountUserId, payload).Returns(new PlayerProfileImageData
            {
                ProfileOwnerUserId = AccountUserId,
                ProfileImageId = imageId
            });

            PlayerProfileImageReference result = _service.ChangeOwnProfileImage(new ProfileImageUpload
            {
                SelectedProfileImageBytes = payload
            });
            bool matchesExpected = result.ProfileOwnerUserId == AccountUserId &&
                result.ProfileImageId == imageId;

            Assert.That(matchesExpected, Is.True);
        }

        [Test]
        public void GetPlayerProfileImages_ValidOwners_MapsReturnedReferences()
        {
            Guid imageId = Guid.NewGuid();
            _useCase.GetPlayerProfileImages(Arg.Any<int[]>()).Returns(new[]
            {
                new PlayerProfileImageData { ProfileOwnerUserId = SecondaryOwnerId, ProfileImageId = imageId }
            });

            PlayerProfileImageReference[] result = _service.GetPlayerProfileImages(new[] { SecondaryOwnerId });
            bool matchesExpected = result.Length == SingleCount &&
                result[ZeroCount].ProfileOwnerUserId == SecondaryOwnerId &&
                result[ZeroCount].ProfileImageId == imageId;

            Assert.That(matchesExpected, Is.True);
        }

        [Test]
        public void GetProfileImage_ValidImageId_ReturnsContentWithIdAndBytes()
        {
            Guid imageId = Guid.NewGuid();
            byte[] expectedBytes = { ThirdPayloadByte, SecondPayloadByte, FirstPayloadByte };
            _useCase.GetProfileImage(imageId).Returns(expectedBytes);

            ProfileImageContent content = _service.GetProfileImage(imageId);
            bool matchesExpected = content.ProfileImageId == imageId &&
                content.NormalizedProfileImageBytes == expectedBytes;

            Assert.That(matchesExpected, Is.True);
        }

        [Test]
        public void GetProfileImage_ProfileImageExceptionWithoutInner_ThrowsTypedFault()
        {
            _useCase.GetProfileImage(Arg.Any<Guid>())
                .Returns(_ => throw new ProfileImageException(ProfileImageFailureCodes.ImageNotFound));

            FaultException<ProfileImageFault> fault = ExceptionCapture.Capture<FaultException<ProfileImageFault>>(
                () => _service.GetProfileImage(Guid.NewGuid()));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(ProfileImageFailureCodes.ImageNotFound));
        }

        [Test]
        public void GetProfileImage_ProfileImageExceptionWithInner_LogsErrorAndThrowsTypedFault()
        {
            int errorCount = ZeroCount;
            _logger.When(logger => logger.Error(Arg.Any<Exception>(), Arg.Any<string>())).Do(_ => errorCount++);
            _useCase.GetProfileImage(Arg.Any<Guid>())
                .Returns(_ => throw new ProfileImageException(
                    ProfileImageFailureCodes.ImageStorageUnavailable,
                    new InvalidOperationException(StorageFailureDetail)));

            FaultException<ProfileImageFault> fault = ExceptionCapture.Capture<FaultException<ProfileImageFault>>(
                () => _service.GetProfileImage(Guid.NewGuid()));
            bool loggedAndFaulted = errorCount == SingleCount &&
                fault.Detail.FailureCode == ProfileImageFailureCodes.ImageStorageUnavailable;

            Assert.That(loggedAndFaulted, Is.True);
        }

        [Test]
        public void GetPlayerProfileImages_InvalidOperationException_ThrowsStorageUnavailableFault()
        {
            _useCase.GetPlayerProfileImages(Arg.Any<int[]>())
                .Returns(_ => throw new InvalidOperationException(StorageFailureDetail));

            FaultException<ProfileImageFault> fault = ExceptionCapture.Capture<FaultException<ProfileImageFault>>(
                () => _service.GetPlayerProfileImages(new[] { SecondaryOwnerId }));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(ProfileImageFailureCodes.ImageStorageUnavailable));
        }

        [Test]
        public void SubscribeProfileImageChanges_NullOwners_ThrowsInvalidImageRequestFault()
        {
            FaultException<ProfileImageFault> fault = ExceptionCapture.Capture<FaultException<ProfileImageFault>>(
                () => _service.SubscribeProfileImageChanges(null));

            Assert.That(fault.Detail.FailureCode, Is.EqualTo(ProfileImageFailureCodes.InvalidImageRequest));
        }

        [Test]
        public void SubscribeProfileImageChanges_ValidSubscriber_ReceivesPublishedNotification()
        {
            IContextChannel channel = Substitute.For<IContextChannel, IProfileImageCallback>();
            channel.SessionId.Returns(SessionIdPrefix + SingleCount);
            ManualResetEventSlim delivered = new ManualResetEventSlim(false);
            ((IProfileImageCallback)channel)
                .When(callback => callback.OnPlayerProfileImageChanged(AccountUserId))
                .Do(_ => delivered.Set());
            using (TestOperationContextScope.Create(channel, channel.SessionId))
            {
                _service.SubscribeProfileImageChanges(new[] { AccountUserId, InvalidGuestOwnerId });
            }
            _accessPolicy.ResolveAllowedAccountUserId(Arg.Any<string>()).Returns(AccountUserId);
            _useCase.ChangeOwnProfileImage(AccountUserId, Arg.Any<byte[]>()).Returns(new PlayerProfileImageData
            {
                ProfileOwnerUserId = AccountUserId,
                ProfileImageId = Guid.NewGuid()
            });

            _service.ChangeOwnProfileImage(new ProfileImageUpload
            {
                SelectedProfileImageBytes = new[] { FirstPayloadByte }
            });
            bool wasDelivered = delivered.Wait(TimeSpan.FromSeconds(WaitSeconds));
            channel.Closed += Raise.Event();
            channel.Faulted += Raise.Event();

            Assert.That(wasDelivered, Is.True);
        }

        [Test]
        public void ProfileImageSubscriptions_CallbackThrowsCommunicationException_LogsWarning()
        {
            bool warningLogged = VerifySubscriptionCallbackException(new CommunicationException());

            Assert.That(warningLogged, Is.True);
        }

        [Test]
        public void ProfileImageSubscriptions_CallbackThrowsInvalidOperationException_LogsWarning()
        {
            bool warningLogged = VerifySubscriptionCallbackException(
                new InvalidOperationException(StorageFailureDetail));

            Assert.That(warningLogged, Is.True);
        }

        [Test]
        public void ProfileImageSubscriptions_CallbackThrowsTimeoutException_LogsWarning()
        {
            bool warningLogged = VerifySubscriptionCallbackException(new TimeoutException());

            Assert.That(warningLogged, Is.True);
        }

        [Test]
        public void ProfileImageSubscriptions_ExceedingMaxSubscriptions_ThrowsImageServiceBusy()
        {
            ProfileImageSubscriptions subscriptions = new ProfileImageSubscriptions(_logger);
            for (int index = ZeroCount; index < MaximumSubscriptions; index++)
            {
                IContextChannel channel = Substitute.For<IContextChannel, IProfileImageCallback>();
                channel.SessionId.Returns(SessionIdPrefix + index);
                using (TestOperationContextScope.Create(channel, channel.SessionId))
                {
                    subscriptions.Subscribe(new[] { AccountUserId });
                }
            }
            IContextChannel overflowChannel = Substitute.For<IContextChannel, IProfileImageCallback>();
            overflowChannel.SessionId.Returns(OverflowSessionId);

            ProfileImageException failure;
            using (TestOperationContextScope.Create(overflowChannel, overflowChannel.SessionId))
            {
                failure = ExceptionCapture.Capture<ProfileImageException>(
                    () => subscriptions.Subscribe(new[] { AccountUserId }));
            }

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodes.ImageServiceBusy));
        }

        private bool VerifySubscriptionCallbackException(Exception callbackFailure)
        {
            ManualResetEventSlim warningSignal = new ManualResetEventSlim(false);
            _logger.When(logger => logger.Warning(Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => warningSignal.Set());
            ProfileImageSubscriptions subscriptions = new ProfileImageSubscriptions(_logger);
            IContextChannel channel = Substitute.For<IContextChannel, IProfileImageCallback>();
            channel.SessionId.Returns(SessionIdPrefix + callbackFailure.GetType().Name);
            ((IProfileImageCallback)channel)
                .When(callback => callback.OnPlayerProfileImageChanged(AccountUserId))
                .Do(_ => throw callbackFailure);
            using (TestOperationContextScope.Create(channel, channel.SessionId))
            {
                subscriptions.Subscribe(new[] { AccountUserId });
            }

            subscriptions.Publish(AccountUserId);

            return warningSignal.Wait(TimeSpan.FromSeconds(WaitSeconds));
        }
    }
}
