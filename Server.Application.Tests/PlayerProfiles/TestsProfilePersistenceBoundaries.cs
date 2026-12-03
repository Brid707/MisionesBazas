using System;
using System.Collections.Generic;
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
    public sealed class TestsProfilePersistenceBoundaries
    {
        private const int RegisteredAccountId = 42;
        private IProfileImageProcessor _processor;
        private IProfileImageStorage _storage;
        private IPlayerProfileRepository _repository;
        private ProfileImageUseCase _imageUseCase;
        private PlayerProfileUseCase _profileUseCase;
        [SetUp]
        public void SetUp()
        {
            _processor = Substitute.For<IProfileImageProcessor>();
            _storage = Substitute.For<IProfileImageStorage>();
            _repository = Substitute.For<IPlayerProfileRepository>();
            IIdentifierGenerator identifierGenerator = Substitute.For<IIdentifierGenerator>();
            identifierGenerator.NewGuid().Returns(_ => Guid.NewGuid());
            _imageUseCase = new ProfileImageUseCase(new ProfileImageDependencies
            {
                ProfileImageProcessor = _processor,
                ProfileImageStorage = _storage,
                PlayerProfileRepository = _repository,
                IdentifierGenerator = identifierGenerator
            });
            _profileUseCase = new PlayerProfileUseCase(_repository);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ChangeOwnProfileImage_Guest_RejectsAuthentication(int guestId)
        {
            byte[] selectedImage =
            {
                1
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(() => _imageUseCase
                .ChangeOwnProfileImage(guestId, selectedImage));

            Assert.That(failure, Is.TypeOf<ProfileImageException>());
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ChangeOwnProfileImage_Guest_DoesNotProcessImage(int guestId)
        {
            byte[] selectedImage =
            {
                1
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(() => _imageUseCase
                .ChangeOwnProfileImage(guestId, selectedImage));

            Assert.That(_processor.ReceivedCalls(), Is.Empty);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ChangeOwnProfileImage_Guest_DoesNotWriteImage(int guestId)
        {
            byte[] selectedImage =
            {
                1
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(() => _imageUseCase
                .ChangeOwnProfileImage(guestId, selectedImage));

            Assert.That(_storage.ReceivedCalls(), Is.Empty);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ChangeOwnProfileImage_Guest_DoesNotAccessRepository(int guestId)
        {
            byte[] selectedImage =
            {
                1
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(() => _imageUseCase
                .ChangeOwnProfileImage(guestId, selectedImage));

            Assert.That(_repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void ChangeOwnProfileImage_DatabaseFailure_PropagatesDatabaseFailure()
        {
            _processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(new byte[] { 7, 8 });
            _repository.ReplaceProfileImage(RegisteredAccountId,
                Arg.Any<Guid>()).Returns(_ => throw new InvalidOperationException("Simulated database unavailable"));

            InvalidOperationException failure = ExceptionCapture.Capture<InvalidOperationException>(()
                => _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 }));

            Assert.That(failure, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void ChangeOwnProfileImage_DatabaseFailure_DeletesOrphanImage()
        {
            _processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(new byte[] { 7, 8 });
            _repository.ReplaceProfileImage(RegisteredAccountId,
                Arg.Any<Guid>()).Returns(_ => throw new InvalidOperationException("Simulated database unavailable"));

            InvalidOperationException failure = ExceptionCapture.Capture<InvalidOperationException>(()
                => _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 }));

            Assert.That(_storage.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IProfileImageStorage.DeleteProfileImage) && (Guid)call.GetArguments()[0]
                == GetSavedImageId()), Is.EqualTo(1));
        }

        [Test]
        public void ChangeOwnProfileImage_ValidImage_ReturnsAuthenticatedOwner()
        {
            var recordedOperations = new List<string>();
            ConfigureSuccessfulImageReplacement(recordedOperations);

            PlayerProfileImageData result = _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 });

            Assert.That(result.ProfileOwnerUserId, Is.EqualTo(RegisteredAccountId));
        }

        [Test]
        public void ChangeOwnProfileImage_ValidImage_CreatesNewImageIdentifier()
        {
            var recordedOperations = new List<string>();
            ConfigureSuccessfulImageReplacement(recordedOperations);

            PlayerProfileImageData result = _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 });

            Assert.That(result.ProfileImageId, Is.Not.EqualTo(Guid.Empty));
        }

        [Test]
        public void ChangeOwnProfileImage_ValidImage_PersistsBeforeRemovingPreviousImage()
        {
            var recordedOperations = new List<string>();
            ConfigureSuccessfulImageReplacement(recordedOperations);

            PlayerProfileImageData result = _imageUseCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 });

            Assert.That(recordedOperations, Is.EqualTo(new[] { "save", "replace", "delete" }));
        }

        [TestCase(0)]
        [TestCase(300)]
        public void UpdateOwnBiography_ValidCapacity_ReturnsSavedText(int textLength)
        {
            string biography = new string ('a', textLength);
            _repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);

            string savedBiography = _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography);

            Assert.That(savedBiography, Is.EqualTo(biography));
        }

        [TestCase(0)]
        [TestCase(300)]
        public void UpdateOwnBiography_ValidCapacity_WritesBiographyOnce(int textLength)
        {
            string biography = new string ('a', textLength);
            _repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);

            string savedBiography = _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography);

            Assert.That(_repository.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IPlayerProfileRepository.UpdateBiography)), Is.EqualTo(1));
        }

        [TestCase("null")]
        [TestCase("control")]
        [TestCase("surrogate")]
        [TestCase("oversized")]
        public void UpdateOwnBiography_InvalidText_RejectsInvalidText(string invalidTextKind)
        {
            string biography = CreateInvalidBiography(invalidTextKind);

            ArgumentException failure = ExceptionCapture.Capture<ArgumentException>(() => _profileUseCase
                .UpdateOwnBiography(RegisteredAccountId, biography));

            Assert.That(failure, Is.TypeOf<ArgumentException>());
        }

        [TestCase("null")]
        [TestCase("control")]
        [TestCase("surrogate")]
        [TestCase("oversized")]
        public void UpdateOwnBiography_InvalidText_DoesNotWriteInvalidText(string invalidTextKind)
        {
            string biography = CreateInvalidBiography(invalidTextKind);

            ArgumentException failure = ExceptionCapture.Capture<ArgumentException>(() => _profileUseCase
                .UpdateOwnBiography(RegisteredAccountId, biography));

            Assert.That(_repository.ReceivedCalls(), Is.Empty);
        }

        private Guid GetSavedImageId()
        {
            return (Guid)_storage.ReceivedCalls().Single(call => call.GetMethodInfo().Name
                == nameof(IProfileImageStorage.SaveProfileImage)).GetArguments()[0];
        }

        private void ConfigureSuccessfulImageReplacement(List<string> recordedOperations)
        {
            Guid previousImageId = Guid.NewGuid();
            _processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(new byte[] { 7, 8 });
            _storage.When(storage => storage.SaveProfileImage(Arg.Any<Guid>(),
                Arg.Any<byte[]>())).Do(_ => recordedOperations.Add("save"));
            _repository.ReplaceProfileImage(RegisteredAccountId, Arg.Any<Guid>()).Returns(_ =>
            {
                recordedOperations.Add("replace");
                return previousImageId;
            });
            _storage.When(storage => storage.DeleteProfileImage(previousImageId)).Do(_ => recordedOperations
                .Add("delete"));
        }

        private static string CreateInvalidBiography(string invalidTextKind)
        {
            string biography = null;
            switch (invalidTextKind)
            {
                case "control":
                    biography = "\u0001";
                    break;
                case "surrogate":
                    biography = new string ((char)0xD800, 1);
                    break;
                case "oversized":
                    biography = new string ('a', 301);
                    break;
            }

            return biography;
        }
    }
}
