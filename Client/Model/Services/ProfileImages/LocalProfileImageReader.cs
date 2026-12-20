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
            LocalProfileImageReadResult readResult = new LocalProfileImageReadResult();
            using (FileStream imageStream = new FileStream(selectedImagePath, FileMode.Open,
                FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(imageStream))
            {
                LocalProfileImageReadStatus status = ResolveLengthStatus(imageStream.Length);
                if (status == LocalProfileImageReadStatus.Succeeded)
                {
                    byte[] selectedBytes = reader.ReadBytes(
                        ProfileImageLimitPolicy.MaximumUploadBytes + OverflowProbeBytes);
                    status = ResolveLengthStatus(selectedBytes.Length);
                    if (status == LocalProfileImageReadStatus.Succeeded)
                    {
                        readResult.ImageBytes = selectedBytes;
                    }
                }

                readResult.Status = status;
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
