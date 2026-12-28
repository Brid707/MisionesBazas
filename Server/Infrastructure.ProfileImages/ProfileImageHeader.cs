using System;
using System.Linq;
using System.Text;
using Application.Models;
using ProfileImages;

namespace Infrastructure.ProfileImages
{
    internal static class ProfileImageHeader
    {
        private const int PngMinimumHeaderLength = 24;
        private const int PngSignatureLength = 8;
        private const int PngIhdrNameOffset = 12;
        private const int PngIhdrNameLength = 4;
        private const string PngIhdrChunkName = "IHDR";
        private const int PngWidthOffset = 16;
        private const int PngHeightOffset = 20;
        private const int JpegMinimumHeaderLength = 4;
        private const int JpegInitialSegmentPosition = 2;
        private const int JpegMinimumRemainingBytesForMarker = 3;
        private const byte JpegMarkerPrefix = 255;
        private const byte JpegStartOfImageMarker = 216;
        private const int JpegStartOfFrame0Marker = 192;
        private const int JpegStartOfFrame1Marker = 193;
        private const int JpegStartOfFrame2Marker = 194;
        private const int JpegMinimumSofSegmentLength = 8;
        private const int JpegSofHeightHighByteOffset = 3;
        private const int JpegSofHeightLowByteOffset = 4;
        private const int JpegSofWidthHighByteOffset = 5;
        private const int JpegSofWidthLowByteOffset = 6;
        private const int JpegMinimumSegmentLength = 2;
        private const int JpegLengthFieldByteCount = 2;
        private const int ByteMultiplier = 256;
        private const int BigEndianByte0Shift = 24;
        private const int BigEndianByte1Shift = 16;
        private const int BigEndianByte2Shift = 8;
        private const int BigEndianByte1Offset = 1;
        private const int BigEndianByte2Offset = 2;
        private const int BigEndianByte3Offset = 3;

        private static readonly byte[] PngSignature = { 137, 80, 78, 71, 13, 10, 26, 10 };

        internal static void ValidateDimensions(byte[] imageBytes)
        {
            ImageDimensions dimensions;
            if (HasPngHeader(imageBytes))
            {
                int pngWidth = ReadBigEndianInteger(imageBytes, PngWidthOffset);
                int pngHeight = ReadBigEndianInteger(imageBytes, PngHeightOffset);
                dimensions = new ImageDimensions(pngWidth, pngHeight);
            }
            else
            {
                dimensions = ReadJpegDimensions(imageBytes);
            }

            ValidatePixelBudget(dimensions.Width, dimensions.Height);
        }

        private static bool HasPngHeader(byte[] imageBytes)
        {
            return imageBytes.Length >= PngMinimumHeaderLength &&
                imageBytes.Take(PngSignatureLength).SequenceEqual(PngSignature) &&
                Encoding.ASCII.GetString(imageBytes, PngIhdrNameOffset, PngIhdrNameLength) == PngIhdrChunkName;
        }

        private static void ValidatePixelBudget(int imageWidth, int imageHeight)
        {
            bool isWithinBudget = imageWidth > 0 && imageHeight > 0 &&
                imageWidth <= ProfileImageLimitPolicy.MaximumSourceDimension &&
                imageHeight <= ProfileImageLimitPolicy.MaximumSourceDimension &&
                (long)imageWidth * imageHeight <= ProfileImageLimitPolicy.MaximumPixelCount;
            if (!isWithinBudget)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageDimensionsExceeded);
            }
        }

        private static ImageDimensions ReadJpegDimensions(byte[] imageBytes)
        {
            int imageWidth = 0;
            int imageHeight = 0;
            if (imageBytes.Length < JpegMinimumHeaderLength || imageBytes[0] != JpegMarkerPrefix ||
                imageBytes[1] != JpegStartOfImageMarker)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageFormat);
            }
            int segmentPosition = JpegInitialSegmentPosition;
            while (segmentPosition + JpegMinimumRemainingBytesForMarker < imageBytes.Length && imageWidth == 0)
            {
                int segmentMarker = ReadJpegMarker(imageBytes, ref segmentPosition);
                int segmentLength = ReadSegmentLength(imageBytes, segmentPosition);
                bool hasDimensions = segmentMarker == JpegStartOfFrame0Marker ||
                    segmentMarker == JpegStartOfFrame1Marker || segmentMarker == JpegStartOfFrame2Marker;
                if (hasDimensions && segmentLength >= JpegMinimumSofSegmentLength)
                {
                    imageHeight = imageBytes[segmentPosition + JpegSofHeightHighByteOffset] * ByteMultiplier +
                        imageBytes[segmentPosition + JpegSofHeightLowByteOffset];
                    imageWidth = imageBytes[segmentPosition + JpegSofWidthHighByteOffset] * ByteMultiplier +
                        imageBytes[segmentPosition + JpegSofWidthLowByteOffset];
                }
                segmentPosition += segmentLength;
            }

            return new ImageDimensions(imageWidth, imageHeight);
        }

        private static int ReadJpegMarker(byte[] imageBytes, ref int segmentPosition)
        {
            if (imageBytes[segmentPosition++] != JpegMarkerPrefix)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageFormat);
            }
            while (segmentPosition < imageBytes.Length && imageBytes[segmentPosition] == JpegMarkerPrefix)
            {
                segmentPosition++;
            }
            if (segmentPosition + JpegLengthFieldByteCount >= imageBytes.Length)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageFormat);
            }
            return imageBytes[segmentPosition++];
        }

        private static int ReadSegmentLength(byte[] imageBytes, int segmentPosition)
        {
            int segmentLength = imageBytes[segmentPosition] * ByteMultiplier + imageBytes[segmentPosition + 1];
            if (segmentLength < JpegMinimumSegmentLength || segmentLength > imageBytes.Length - segmentPosition)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageFormat);
            }
            return segmentLength;
        }

        private static int ReadBigEndianInteger(byte[] bytes, int position)
        {
            return (bytes[position] << BigEndianByte0Shift) |
                (bytes[position + BigEndianByte1Offset] << BigEndianByte1Shift) |
                (bytes[position + BigEndianByte2Offset] << BigEndianByte2Shift) |
                bytes[position + BigEndianByte3Offset];
        }
    }
}
