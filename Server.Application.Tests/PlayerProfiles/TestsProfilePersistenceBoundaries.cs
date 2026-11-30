using System;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsProfilePersistenceBoundaries
    {
        private const int RegisteredAccountId = 42;

        [TestCase(0)]
        [TestCase(-1)]
        public void ChangeImage_GuestIsRejectedBeforeProcessingOrPersistence(int guestId)
        {
            var processor = Substitute.For<IProfileImageProcessor>();
            var storage = Substitute.For<IProfileImageStorage>();
            var repository = Substitute.For<IPlayerProfileRepository>();
            var useCase = new ProfileImageUseCase(processor, storage, repository);
            Assert.Throws<ProfileImageException>(() => useCase.ChangeOwnProfileImage(guestId, new byte[] { 1 }));
            Assert.That(processor.ReceivedCalls(), Is.Empty);
            Assert.That(storage.ReceivedCalls(), Is.Empty);
            Assert.That(repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void ChangeImage_DatabaseFails_DeletesOrphanAndPropagatesFailure()
        {
            var processor = Substitute.For<IProfileImageProcessor>();
            var storage = Substitute.For<IProfileImageStorage>();
            var repository = Substitute.For<IPlayerProfileRepository>();
            byte[] normalizedBytes = { 7, 8 };
            processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(normalizedBytes);
            repository.ReplaceProfileImage(RegisteredAccountId, Arg.Any<Guid>())
                .Returns(_ => throw new InvalidOperationException("Simulated database unavailable"));
            var useCase = new ProfileImageUseCase(processor, storage, repository);
            Assert.Throws<InvalidOperationException>(() =>
                useCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 }));
            var savedCall = System.Linq.Enumerable.Single(storage.ReceivedCalls(),
                call => call.GetMethodInfo().Name == nameof(IProfileImageStorage.SaveProfileImage));
            Guid orphanImageId = (Guid)savedCall.GetArguments()[0];
            storage.Received(1).DeleteProfileImage(orphanImageId);
        }

        [Test]
        public void ChangeImage_Success_PersistsNewVersionBeforeDeletingPreviousImage()
        {
            var processor = Substitute.For<IProfileImageProcessor>();
            var storage = Substitute.For<IProfileImageStorage>();
            var repository = Substitute.For<IPlayerProfileRepository>();
            Guid previousImageId = Guid.NewGuid();
            byte[] normalizedBytes = { 7, 8 };
            processor.NormalizeProfileImage(Arg.Any<byte[]>()).Returns(normalizedBytes);
            repository.ReplaceProfileImage(RegisteredAccountId, Arg.Any<Guid>()).Returns(previousImageId);
            var useCase = new ProfileImageUseCase(processor, storage, repository);
            var result = useCase.ChangeOwnProfileImage(RegisteredAccountId, new byte[] { 1 });
            Assert.That(result.ProfileOwnerUserId, Is.EqualTo(RegisteredAccountId));
            Assert.That(result.ProfileImageId, Is.Not.EqualTo(Guid.Empty));
            Received.InOrder(() =>
            {
                storage.SaveProfileImage(result.ProfileImageId, normalizedBytes);
                repository.ReplaceProfileImage(RegisteredAccountId, result.ProfileImageId);
                storage.DeleteProfileImage(previousImageId);
            });
        }

        [TestCase(0)]
        [TestCase(300)]
        public void Biography_ValidCapacity_IsDelegatedToRepository(int textLength)
        {
            var repository = Substitute.For<IPlayerProfileRepository>();
            string biography = new string('a', textLength);
            repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);
            var useCase = new PlayerProfileUseCase(repository);
            Assert.That(useCase.UpdateOwnBiography(RegisteredAccountId, biography), Is.EqualTo(biography));
            repository.Received(1).UpdateBiography(RegisteredAccountId, biography);
        }

        [TestCase(null)]
        [TestCase("\u0001")]
        public void Biography_InvalidText_IsRejectedBeforeRepository(string biography)
        {
            var repository = Substitute.For<IPlayerProfileRepository>();
            var useCase = new PlayerProfileUseCase(repository);
            Assert.Throws<ArgumentException>(() => useCase.UpdateOwnBiography(RegisteredAccountId, biography));
            Assert.That(repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void Biography_UnpairedSurrogate_IsRejectedBeforeRepository()
        {
            var repository = Substitute.For<IPlayerProfileRepository>();
            var useCase = new PlayerProfileUseCase(repository);
            string malformedText = new string((char)0xD800, 1);
            Assert.Throws<ArgumentException>(() => useCase.UpdateOwnBiography(RegisteredAccountId, malformedText));
            Assert.That(repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void Biography_AboveSqlCapacity_IsRejectedBeforeRepository()
        {
            var repository = Substitute.For<IPlayerProfileRepository>();
            var useCase = new PlayerProfileUseCase(repository);
            Assert.Throws<ArgumentException>(() =>
                useCase.UpdateOwnBiography(RegisteredAccountId, new string('a', 301)));
            Assert.That(repository.ReceivedCalls(), Is.Empty);
        }
    }
}
