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
        private const int EmptyBiographyLength = 0;
        private const int MaximumBiographyLength = 300;
        private const int OversizedBiographyLength = 301;
        private const int ExpectedWriteCallCount = 1;
        private const char BiographyFillChar = 'a';
        private const char UnpairedSurrogateChar = '\uD800';
        private const string ControlCharacterText = "\u0001";
        private const string NullTextKind = "null";
        private const string ControlTextKind = "control";
        private const string SurrogateTextKind = "surrogate";
        private const string OversizedTextKind = "oversized";
        private IPlayerProfileRepository _repository;
        private PlayerProfileUseCase _profileUseCase;

        [SetUp]
        public void SetUp()
        {
            _repository = Substitute.For<IPlayerProfileRepository>();
            _profileUseCase = new PlayerProfileUseCase(_repository, Substitute.For<IExperienceRepository>(),
                new LastKnownAccountDataRegistry());
        }

        [TestCase(EmptyBiographyLength)]
        [TestCase(MaximumBiographyLength)]
        public void UpdateOwnBiography_ValidCapacity_ReturnsSavedText(int textLength)
        {
            string biography = new string(BiographyFillChar, textLength);
            _repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);

            string savedBiography = _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography);

            Assert.That(savedBiography, Is.EqualTo(biography));
        }

        [TestCase(EmptyBiographyLength)]
        [TestCase(MaximumBiographyLength)]
        public void UpdateOwnBiography_ValidCapacity_WritesOnce(int textLength)
        {
            string biography = new string(BiographyFillChar, textLength);
            _repository.UpdateBiography(RegisteredAccountId, biography).Returns(biography);

            _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography);

            Assert.That(_repository.ReceivedCalls().Count(call => call.GetMethodInfo().Name
                == nameof(IPlayerProfileRepository.UpdateBiography)), Is.EqualTo(ExpectedWriteCallCount));
        }

        [TestCase(NullTextKind)]
        [TestCase(ControlTextKind)]
        [TestCase(SurrogateTextKind)]
        [TestCase(OversizedTextKind)]
        public void UpdateOwnBiography_InvalidText_ThrowsArgumentException(string invalidTextKind)
        {
            string biography = CreateInvalidBiography(invalidTextKind);

            ArgumentException failure = ExceptionCapture.Capture<ArgumentException>(()
                => _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography));

            Assert.That(failure, Is.TypeOf<ArgumentException>());
        }

        [TestCase(NullTextKind)]
        [TestCase(ControlTextKind)]
        [TestCase(SurrogateTextKind)]
        [TestCase(OversizedTextKind)]
        public void UpdateOwnBiography_InvalidText_DoesNotWrite(string invalidTextKind)
        {
            string biography = CreateInvalidBiography(invalidTextKind);

            ExceptionCapture.Capture<ArgumentException>(()
                => _profileUseCase.UpdateOwnBiography(RegisteredAccountId, biography));

            Assert.That(_repository.ReceivedCalls(), Is.Empty);
        }

        private static string CreateInvalidBiography(string invalidTextKind)
        {
            string biography;
            switch (invalidTextKind)
            {
                case NullTextKind:
                    biography = null;
                    break;
                case ControlTextKind:
                    biography = ControlCharacterText;
                    break;
                case SurrogateTextKind:
                    biography = UnpairedSurrogateChar.ToString();
                    break;
                case OversizedTextKind:
                    biography = new string(BiographyFillChar, OversizedBiographyLength);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(invalidTextKind));
            }

            return biography;
        }
    }
}
