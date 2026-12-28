using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Application.Models;
using Infrastructure.ProfileImages;
using NUnit.Framework;
using ProfileImages;
using TestSupport;

namespace Server.Infrastructure.ProfileImages.Tests
{
    [TestFixture]
    public sealed class TestsProfileImageHeadersAndEdgeCases
    {
        private const int SmallImageDimension = 16;
        private const int OversizedWidth = 5000;
        private const int OversizedHeight = 5000;
        private const int ZeroLength = 0;

        private const byte JpegMarkerPrefix = 0xFF;
        private const byte JpegSoiMarker = 0xD8;
        private const byte JpegSof0Marker = 0xC0;
        private const byte JpegInvalidPrefix = 0x00;
        private const byte JpegShortLengthHigh = 0x00;
        private const byte JpegShortLengthLow = 0x01;
        private const byte JpegSofLengthLow = 0x0B;
        private const byte JpegPrecisionBits = 0x08;
        private const byte OversizedHighByte = 0x13;
        private const byte OversizedLowByte = 0x88;

        private const int FirstByteShift = 24;
        private const int SecondByteShift = 16;
        private const int ThirdByteShift = 8;

        private static readonly byte[] PngSignatureBytes = { 137, 80, 78, 71, 13, 10, 26, 10 };
        private static readonly byte[] PngHeaderChunkBytes = { 0, 0, 0, 13, 73, 72, 68, 82 };

        private ProfileImageProcessor _processor;

        [SetUp]
        public void SetUp()
        {
            _processor = new ProfileImageProcessor();
        }

        [Test]
        public void NormalizeProfileImage_ValidJpegImage_ReturnsNormalizedPngBytes()
        {
            byte[] jpegBytes = CreateValidJpegBytes(SmallImageDimension, SmallImageDimension);

            byte[] normalized = _processor.NormalizeProfileImage(jpegBytes);

            Assert.That(normalized.Length, Is.GreaterThan(ZeroLength));
        }

        [Test]
        public void NormalizeProfileImage_TruncatedJpegMissingMarkerPrefix_ThrowsInvalidImageFormat()
        {
            byte[] badJpeg =
            {
                JpegMarkerPrefix, JpegSoiMarker, JpegInvalidPrefix, JpegInvalidPrefix,
                JpegInvalidPrefix, JpegInvalidPrefix
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(
                () => _processor.NormalizeProfileImage(badJpeg));

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodeCatalog.InvalidImageFormat));
        }

        [Test]
        public void NormalizeProfileImage_JpegWithInvalidSegmentLength_ThrowsInvalidImageFormat()
        {
            byte[] badLengthJpeg =
            {
                JpegMarkerPrefix, JpegSoiMarker, JpegMarkerPrefix, JpegMarkerPrefix,
                JpegSof0Marker, JpegShortLengthHigh, JpegShortLengthLow, JpegInvalidPrefix
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(
                () => _processor.NormalizeProfileImage(badLengthJpeg));

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodeCatalog.InvalidImageFormat));
        }

        [Test]
        public void NormalizeProfileImage_JpegWithTruncatedMarkerAtEnd_ThrowsInvalidImageFormat()
        {
            byte[] truncatedMarkerJpeg =
            {
                JpegMarkerPrefix, JpegSoiMarker, JpegMarkerPrefix, JpegMarkerPrefix,
                JpegMarkerPrefix, JpegSof0Marker
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(
                () => _processor.NormalizeProfileImage(truncatedMarkerJpeg));

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodeCatalog.InvalidImageFormat));
        }

        [Test]
        public void NormalizeProfileImage_JpegWithOversizedSofDimensions_ThrowsImageDimensionsExceeded()
        {
            byte[] oversizedJpeg =
            {
                JpegMarkerPrefix, JpegSoiMarker, JpegMarkerPrefix, JpegSof0Marker,
                JpegShortLengthHigh, JpegSofLengthLow, JpegPrecisionBits,
                OversizedHighByte, OversizedLowByte, OversizedHighByte, OversizedLowByte,
                JpegInvalidPrefix, JpegInvalidPrefix, JpegInvalidPrefix, JpegInvalidPrefix
            };

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(
                () => _processor.NormalizeProfileImage(oversizedJpeg));

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodeCatalog.ImageDimensionsExceeded));
        }

        [Test]
        public void NormalizeProfileImage_PngWithOversizedHeaderDimensions_ThrowsImageDimensionsExceeded()
        {
            byte[] pngHeader = CreatePngHeaderBytes(OversizedWidth, OversizedHeight);

            ProfileImageException failure = ExceptionCapture.Capture<ProfileImageException>(
                () => _processor.NormalizeProfileImage(pngHeader));

            Assert.That(failure.FailureCode, Is.EqualTo(ProfileImageFailureCodeCatalog.ImageDimensionsExceeded));
        }

        private static byte[] CreateValidJpegBytes(int width, int height)
        {
            using (Bitmap bitmap = new Bitmap(width, height))
            using (MemoryStream stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Jpeg);

                return stream.ToArray();
            }
        }

        private static byte[] CreatePngHeaderBytes(int width, int height)
        {
            return PngSignatureBytes.Concat(PngHeaderChunkBytes)
                .Concat(CreateBigEndianBytes(width))
                .Concat(CreateBigEndianBytes(height))
                .ToArray();
        }

        private static byte[] CreateBigEndianBytes(int value)
        {
            return new[]
            {
                (byte)(value >> FirstByteShift), (byte)(value >> SecondByteShift),
                (byte)(value >> ThirdByteShift), (byte)value
            };
        }
    }
}
