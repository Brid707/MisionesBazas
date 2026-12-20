using System;
using System.IO;
using Application.Models;
using Application.Ports;
using ProfileImages;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Infrastructure.ProfileImages
{
    /// <summary>
    /// Stores generated profile image names and logs cleanup failures without losing a saved profile.
    /// </summary>
    public sealed class FileProfileImageStorage : IProfileImageStorage
    {
        private const string PendingImageExtension = ".pending";
        private const string ImageFilePrefix = "Avatar_Profile_";
        private const string ImageFileExtension = ".png";
        private const string GuidFormatSpecifier = "N";
        private const string CleanupFailedLogTemplate = "Profile image cleanup failed for {ImageFile}.";
        private const string CleanupDeniedLogTemplate = "Profile image cleanup was denied for {ImageFile}.";

        private readonly string _profileImagesDirectoryPath;
        private readonly ILoggerService _logger;

        public FileProfileImageStorage(string profileImagesDirectoryPath, ILoggerService logger)
        {
            _profileImagesDirectoryPath = Path.GetFullPath(profileImagesDirectoryPath);
            _logger = logger;
        }

        public void SaveProfileImage(Guid profileImageId, byte[] normalizedProfileImageBytes)
        {
            string imagePath = GetImagePath(profileImageId);
            string pendingImagePath = imagePath + PendingImageExtension;
            try
            {
                Directory.CreateDirectory(_profileImagesDirectoryPath);
                using (var imageStream = new FileStream(pendingImagePath, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None))
                {
                    imageStream.Write(normalizedProfileImageBytes, 0, normalizedProfileImageBytes.Length);
                    imageStream.Flush(true);
                }
                File.Move(pendingImagePath, imagePath);
            }
            catch (IOException ex)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageStorageUnavailable, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageStorageUnavailable, ex);
            }
            finally
            {
                DeleteFileIfPresent(pendingImagePath);
            }
        }

        public byte[] ReadProfileImage(Guid profileImageId)
        {
            byte[] imageBytes;
            try
            {
                imageBytes = ReadProfileImageCore(profileImageId);
            }
            catch (IOException ex)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageStorageUnavailable, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageStorageUnavailable, ex);
            }

            return imageBytes;
        }

        private byte[] ReadProfileImageCore(Guid profileImageId)
        {
            string imagePath = GetImagePath(profileImageId);
            var imageFile = new FileInfo(imagePath);
            if (!imageFile.Exists)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageNotFound);
            }
            if (imageFile.Length > ProfileImageLimitPolicy.MaximumStoredImageBytes)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidStoredImage);
            }
            byte[] imageBytes;
            using (var imageStream = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var imageReader = new BinaryReader(imageStream))
            {
                imageBytes = imageReader.ReadBytes(ProfileImageLimitPolicy.MaximumStoredImageBytes + 1);
                if (imageBytes.Length > ProfileImageLimitPolicy.MaximumStoredImageBytes)
                {
                    throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidStoredImage);
                }
            }
            return imageBytes;
        }

        public void DeleteProfileImage(Guid profileImageId)
        {
            if (profileImageId != Guid.Empty)
            {
                DeleteFileIfPresent(GetImagePath(profileImageId));
            }
        }

        private void DeleteFileIfPresent(string imagePath)
        {
            try
            {
                File.Delete(imagePath);
            }
            catch (IOException ex)
            {
                _logger.Error(ex, CleanupFailedLogTemplate, Path.GetFileName(imagePath));
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.Error(ex, CleanupDeniedLogTemplate, Path.GetFileName(imagePath));
            }
        }

        private string GetImagePath(Guid profileImageId)
        {
            return Path.Combine(_profileImagesDirectoryPath,
                ImageFilePrefix + profileImageId.ToString(GuidFormatSpecifier) + ImageFileExtension);
        }
    }
}
