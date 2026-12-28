using System;
using System.IO;
using ProfileImages;

namespace Model.Services
{
    /// <summary>Reads a selected local image file while enforcing the shared maximum upload size.</summary>
    public sealed class LocalProfileImageReader : ILocalProfileImageReader
    {
        private const int EmptyFileLength = 0;
        private const int OverflowProbeBytes = 1;

        public LocalProfileImageReadResult ReadImageFile(string selectedImagePath)
        {
            LocalProfileImageReadResult readResult;
            try
            {
                readResult = ReadImageFromStream(selectedImagePath);
            }
            catch (IOException ex)
            {
                throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.ImageFileUnavailable, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.ImageFileUnavailable, ex);
            }

            return readResult;
        }

        private static LocalProfileImageReadResult ReadImageFromStream(string selectedImagePath)
        {
            LocalProfileImageReadResult readResult;
            using (FileStream imageStream = new FileStream(selectedImagePath, FileMode.Open, FileAccess.Read,
                FileShare.Read))
            {
                using (BinaryReader reader = new BinaryReader(imageStream))
                {
                    readResult = ReadImageContent(reader, imageStream.Length);
                }
            }

            return readResult;
        }

        private static LocalProfileImageReadResult ReadImageContent(BinaryReader reader, long imageLength)
        {
            LocalProfileImageReadResult readResult = new LocalProfileImageReadResult
            {
                Status = ResolveLengthStatus(imageLength)
            };
            if (readResult.Status == LocalProfileImageReadStatus.Succeeded)
            {
                byte[] selectedBytes = reader.ReadBytes(
                    ProfileImageLimitPolicy.MaximumUploadBytes + OverflowProbeBytes);
                readResult.Status = ResolveLengthStatus(selectedBytes.Length);
                if (readResult.Status == LocalProfileImageReadStatus.Succeeded)
                {
                    readResult.ImageBytes = selectedBytes;
                }
            }

            return readResult;
        }

        private static LocalProfileImageReadStatus ResolveLengthStatus(long selectedImageLength)
        {
            LocalProfileImageReadStatus status = LocalProfileImageReadStatus.Succeeded;
            if (selectedImageLength == EmptyFileLength)
            {
                status = LocalProfileImageReadStatus.EmptyFile;
            }
            else if (selectedImageLength > ProfileImageLimitPolicy.MaximumUploadBytes)
            {
                status = LocalProfileImageReadStatus.SizeExceeded;
            }

            return status;
        }
    }
}
