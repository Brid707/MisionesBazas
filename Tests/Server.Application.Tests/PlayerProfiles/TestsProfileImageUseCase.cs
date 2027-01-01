using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using ProfileImages;
using TestSupport;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageUseCase
    {
        private const int RegisteredAccountId = 42;
        private const int GuestAccountId = 0;
        private const int NegativeAccountId = -1;
        private const int ImageIdArgumentIndex = 0;
        private const int ExpectedDeleteCallCount = 1;
        private const string DatabaseFailureMessage = "Simulated database unavailable";
        private const string SaveOperation = "save";
        private const string ReplaceOperation = "replace";
        private const string DeleteOperation = "delete";
        private static readonly byte[] SelectedImage = { 1 };
        private static readonly byte[] NormalizedImage = { 7, 8 };
        private static readonly byte[] StoredImage = { 5, 6, 9 };
        private static readonly Guid RequestedImageId = new Guid("8f6d2c51-3b7e-4a90-9c14-5e2d7a1b6f38");
        private static readonly string[] ExpectedOperations = { SaveOperation, ReplaceOperation, DeleteOperation };
        private IProfileImageProcessor _processor;
        private IProfileImageStorage _storage;
        private IPlayerProfileRepository _repository;
        private IActiveProfileImageLookup _activeImageLookup;
        private ProfileImageUseCase _imageUseCase;

        [SetUp]
        public void SetUp()
        {
            _processor = Substitute.For<IProfileImageProcessor>();
            _storage = Substitute.For<IProfileImageStorage>();
            _repository = Substitute.For<IPlayerProfileRepository>();
            _activeImageLookup = Substitute.For<IActiveProfileImageLookup>();
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.GenerateGuid().Returns(_ => Guid.NewGuid());
            _imageUseCase = new ProfileImageUseCase(new ProfileImageDependencyContext
            {
                ProfileImageProcessor = _processor,
                ProfileImageStorage = _storage,
                PlayerProfileRepository = _repository,
                ActiveProfileImageLookup = _activeImageLookup,
                IdentifierGenerator = identifierGenerator,
                LastKnownAccountData = new LastKnownAccountDataRegistry()
            });
        }

        [TestCase(GuestAccountId)]
        [TestCase(NegativeAccountId)]
        public void ChangeOwnProfileImage_Guest_ThrowsProfileImageException(int guestId)
        {
            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(()
                => _imageUseCase.ChangeOwnProfileImage(guestId, SelectedImage));

            Assert.That(failure, Is.TypeOf<ProfileImageException>());
        }

        [TestCase(GuestAccountId)]
        [TestCase(NegativeAccountId)]
        public void ChangeOwnProfileImage_Guest_DoesNotProcessImage(int guestId)
        {
            ExceptionCapture.Capture<ProfileImageException>(()
                => _imageUseCase.ChangeOwnProfileImage(guestId, SelectedImage));

            Assert.That(_processor.ReceivedCalls(), Is.Empty);
        }

        [TestCase(GuestAccountId)]
        [TestCase(NegativeAccountId)]
        public void ChangeOwnProfileImage_Guest_DoesNotStoreImage(int guestId)
        {
            ExceptionCapture.Capture<ProfileImageException>(()
                => _imageUseCase.ChangeOwnProfileImage(guestId, SelectedImage));

            Assert.That(_storage.ReceivedCalls(), Is.Empty);
        }

        [TestCase(GuestAccountId)]
        [TestCase(NegativeAccountId)]
        public void ChangeOwnProfileImage_Guest_DoesNotPersistReference(int guestId)
        {
            ExceptionCapture.Capture<ProfileImageException>(()
                => _imageUseCase.ChangeOwnProfileImage(guestId, SelectedImage));

            Assert.That(_repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void ChangeOwnProfileImage_DatabaseFailure_PropagatesFailure()
        {
            ConfigureDatabaseFailure();

            InvalidOperationException failure = ExceptionCapture.Capture<InvalidOperationException>(()
                => _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, SelectedImage));

            Assert.That(failure, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void ChangeOwnProfileImage_DatabaseFailure_DeletesOrphanImage()
        {
            ConfigureDatabaseFailure();

            ExceptionCapture.Capture<InvalidOperationException>(()
                => _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, SelectedImage));

            Assert.That(_storage.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IProfileImageStorage.DeleteProfileImage)
                && (Guid)call.GetArguments()[ImageIdArgumentIndex] == GetSavedImageId()),
                Is.EqualTo(ExpectedDeleteCallCount));
        }

        [Test]
        public void ChangeOwnProfileImage_ValidImage_ReturnsOwnerUserId()
        {
            ConfigureSuccessfulImageReplacement(new List<string>());

            PlayerProfileImageData result = _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, SelectedImage);

            Assert.That(result.ProfileOwnerUserId, Is.EqualTo(RegisteredAccountId));
        }

        [Test]
        public void ChangeOwnProfileImage_ValidImage_ReturnsNewImageId()
        {
            ConfigureSuccessfulImageReplacement(new List<string>());

            PlayerProfileImageData result = _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, SelectedImage);

            Assert.That(result.ProfileImageId, Is.Not.EqualTo(Guid.Empty));
        }

        [Test]
        public void ChangeOwnProfileImage_ValidImage_PersistsBeforeRemovingPrevious()
        {
            var recordedOperations = new List<string>();
            ConfigureSuccessfulImageReplacement(recordedOperations);

            _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, SelectedImage);

            Assert.That(recordedOperations, Is.EqualTo(ExpectedOperations));
        }

        [Test]
        public void GetProfileImage_ActiveImage_ReturnsStoredBytes()
        {
            _activeImageLookup.IsProfileImageAvailable(RequestedImageId).Returns(true);
            _storage.ReadProfileImage(RequestedImageId).Returns(StoredImage);

            byte[] imageBytes = _imageUseCase.GetProfileImage(RequestedImageId);

            Assert.That(imageBytes, Is.EqualTo(StoredImage));
        }

        [Test]
        public void GetProfileImage_InactiveImage_ReportsImageNotFound()
        {
            _activeImageLookup.IsProfileImageAvailable(RequestedImageId).Returns(false);

            ProfileImageException failure =
                ExceptionCapture.Capture<ProfileImageException>(() => _imageUseCase.GetProfileImage(RequestedImageId));

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodeCatalog.ImageNotFound));
        }

        [Test]
        public void GetProfileImage_EmptyIdentifier_DoesNotQueryActiveImages()
        {
            Guid emptyImageId = Guid.Empty;

            ExceptionCapture.Capture<ProfileImageException>(() => _imageUseCase.GetProfileImage(emptyImageId));

            Assert.That(_activeImageLookup.ReceivedCalls(), Is.Empty);
        }

        private Guid GetSavedImageId()
        {
            return (Guid)_storage.ReceivedCalls().Single(call => call.GetMethodInfo().Name
                == nameof(IProfileImageStorage.SaveProfileImage)).GetArguments()[ImageIdArgumentIndex];
        }

        private void ConfigureDatabaseFailure()
        {
            _processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(NormalizedImage);
            _repository.ReplaceProfileImage(RegisteredAccountId, Arg.Any<Guid>())
                .Returns(_ => throw new InvalidOperationException(DatabaseFailureMessage));
        }

        private static Guid RecordReplaceOperation(List<string> recordedOperations, Guid previousImageId)
        {
            recordedOperations.Add(ReplaceOperation);
            return previousImageId;
        }

        private void ConfigureSuccessfulImageReplacement(List<string> recordedOperations)
        {
            Guid previousImageId = Guid.NewGuid();
            _processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(NormalizedImage);
            _storage.When(storage => storage.SaveProfileImage(Arg.Any<Guid>(), Arg.Any<byte[]>()))
                .Do(_ => recordedOperations.Add(SaveOperation));
            _repository.ReplaceProfileImage(RegisteredAccountId, Arg.Any<Guid>())
                .Returns(_ => RecordReplaceOperation(recordedOperations, previousImageId));
            _storage.When(storage => storage.DeleteProfileImage(previousImageId))
                .Do(_ => recordedOperations.Add(DeleteOperation));
        }
    }
}
