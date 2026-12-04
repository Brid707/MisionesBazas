using System;
using System.Linq;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TestSupport;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsPlayerProfileUseCase
    {
        private const int RegisteredAccountId = 42;
        private IPlayerProfileRepository _repository;
        private PlayerProfileUseCase _profileUseCase;

        [SetUp]
        public void SetUp()
        {
            _repository = Substitute.For<IPlayerProfileRepository>();
            _profileUseCase = new PlayerProfileUseCase(_repository);
        }

        [TestCase(0)]
        [TestCase(300)]
        public void UpdateOwnBiography_ValidCapacity_ReturnsSavedText(int textLength)
        {
            string biography = new string('a', textLength);
            _repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);

            string savedBiography = _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography);

            Assert.That(savedBiography, Is.EqualTo(biography));
        }

        [TestCase(0)]
        [TestCase(300)]
        public void UpdateOwnBiography_ValidCapacity_WritesBiographyOnce(int textLength)
        {
            string biography = new string('a', textLength);
            _repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);

            _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography);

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

            ArgumentException failure = ExceptionCapture.Capture<ArgumentException>(()
                => _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography));

            Assert.That(failure, Is.TypeOf<ArgumentException>());
        }

        [TestCase("null")]
        [TestCase("control")]
        [TestCase("surrogate")]
        [TestCase("oversized")]
        public void UpdateOwnBiography_InvalidText_DoesNotWriteInvalidText(string invalidTextKind)
        {
            string biography = CreateInvalidBiography(invalidTextKind);

            ExceptionCapture.Capture<ArgumentException>(()
                => _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography));

            Assert.That(_repository.ReceivedCalls(), Is.Empty);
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
                    biography = new string((char)0xD800, 1);
                    break;
                case "oversized":
                    biography = new string('a', 301);
                    break;
            }

            return biography;
        }
    }
}
