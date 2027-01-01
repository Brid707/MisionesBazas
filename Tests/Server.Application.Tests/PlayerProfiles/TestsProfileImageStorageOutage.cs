using System;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TestSupport;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageStorageOutage
    {
        private const int OwnerUserId = 42;
        private const int OtherUserId = 43;
        private static readonly byte[] SelectedImage = { 1 };
        private static readonly byte[] StoredImage = { 5, 6, 9 };
        private static readonly Guid KnownImageId = new Guid("8f6d2c51-3b7e-4a90-9c14-5e2d7a1b6f38");
        private static readonly Guid UnknownImageId = new Guid("2b0c7f44-90d1-4f0e-8a55-c1f3b6e7d902");

        private IPlayerProfileRepository _repository;
        private ProfileImageUseCase _imageUseCase;
        private bool _isStorageAvailable;

        [SetUp]
        public void SetUp()
        {
            _isStorageAvailable = true;
            _repository = Substitute.For<IPlayerProfileRepository>();
            _repository.GetProfileImages(Arg.Any<int[]>()).Returns(call => ReadReferences(call.Arg<int[]>()));
            IActiveProfileImageLookup activeImageLookup = Substitute.For<IActiveProfileImageLookup>();
            activeImageLookup.IsProfileImageAvailable(Arg.Any<Guid>()).Returns(_ => IsImageStored());
            IProfileImageStorage storage = Substitute.For<IProfileImageStorage>();
            storage.ReadProfileImage(Arg.Any<Guid>()).Returns(StoredImage);
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.GenerateGuid().Returns(UnknownImageId);
            _imageUseCase = new ProfileImageUseCase(new ProfileImageDependencyContext
            {
                ProfileImageProcessor = Substitute.For<IProfileImageProcessor>(),
                ProfileImageStorage = storage,
                PlayerProfileRepository = _repository,
                ActiveProfileImageLookup = activeImageLookup,
                IdentifierGenerator = identifierGenerator,
                LastKnownAccountData = new LastKnownAccountDataRegistry()
            });
        }

        [Test]
        public void GetPlayerProfileImages_StorageFailsAfterRead_ReturnsLastKnownImageId()
        {
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _isStorageAvailable = false;

            PlayerProfileImageData[] images = _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });

            Assert.That(images.Single().ProfileImageId, Is.EqualTo(KnownImageId));
        }

        [Test]
        public void GetPlayerProfileImages_StorageFailsWithPartlyKnownPlayers_ReturnsOnlyKnownPlayers()
        {
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _isStorageAvailable = false;

            PlayerProfileImageData[] images = _imageUseCase.GetPlayerProfileImages(new[] { OtherUserId, OwnerUserId });

            Assert.That(images.Select(image => image.ProfileOwnerUserId), Is.EqualTo(new[] { OwnerUserId }));
        }

        [Test]
        public void GetPlayerProfileImages_StorageFailsBeforeAnyRead_PropagatesFailure()
        {
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureReferenceFailure();

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetProfileImage_StorageFailsForKnownImage_ReturnsStoredBytes()
        {
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _isStorageAvailable = false;

            byte[] imageBytes = _imageUseCase.GetProfileImage(KnownImageId);

            Assert.That(imageBytes, Is.EqualTo(StoredImage));
        }

        [Test]
        public void GetProfileImage_StorageFailsForUnknownImage_PropagatesFailure()
        {
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureImageFailure(UnknownImageId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void ChangeOwnProfileImage_StorageFailsAfterwards_ForgetsPreviousReference()
        {
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _imageUseCase.ChangeOwnProfileImage(OwnerUserId, SelectedImage);
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureReferenceFailure();

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void ChangeOwnProfileImage_StorageFailsAfterwards_RejectsReplacedImage()
        {
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _imageUseCase.ChangeOwnProfileImage(OwnerUserId, SelectedImage);
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureImageFailure(KnownImageId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetPlayerProfileImages_ImageChangesDuringRead_DoesNotKeepReplacedReference()
        {
            _repository.GetProfileImages(Arg.Any<int[]>()).Returns(_ => ReadReferencesDuringChange());
            _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId });
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureReferenceFailure();

            Assert.That(failure, Is.Not.Null);
        }

        private PlayerProfileUnavailableException CaptureReferenceFailure()
        {
            return ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _imageUseCase.GetPlayerProfileImages(new[] { OwnerUserId }));
        }

        private PlayerProfileUnavailableException CaptureImageFailure(Guid profileImageId)
        {
            return ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _imageUseCase.GetProfileImage(profileImageId));
        }

        private PlayerProfileImageData[] ReadReferencesDuringChange()
        {
            PlayerProfileImageData[] references = ReadReferences(OwnerUserId);
            _imageUseCase.ChangeOwnProfileImage(OwnerUserId, SelectedImage);
            return references;
        }

        private PlayerProfileImageData[] ReadReferences(params int[] ownerUserIds)
        {
            ThrowWhenStorageUnavailable();
            return ownerUserIds.Select(CreateReference).ToArray();
        }

        private static PlayerProfileImageData CreateReference(int ownerUserId)
        {
            return new PlayerProfileImageData { ProfileOwnerUserId = ownerUserId, ProfileImageId = KnownImageId };
        }

        private bool IsImageStored()
        {
            ThrowWhenStorageUnavailable();
            return true;
        }

        private void ThrowWhenStorageUnavailable()
        {
            if (!_isStorageAvailable)
            {
                throw new PlayerProfileUnavailableException();
            }
        }
    }
}
