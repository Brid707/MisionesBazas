using System;
using System.Linq;
using System.Threading;
using Application.Models;
using Application.Ports;
using ProfileImages;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application.UseCases
{
    /// <summary>
    /// Coordinates bounded image processing and replacement through secondary ports.
    /// </summary>
    public sealed class ProfileImageUseCase : IProfileImageUseCase
    {
        private const int AccountUpdateLockStripeCount = 64;
        private const int MaximumConcurrentUploadSlots = 2;
        private const int ImmediateSlotWaitMilliseconds = 0;
        private const string ProfileImageUpdatedSuccessfullyTemplate =
            "Profile image updated successfully for user {UserId} with image ID {ProfileImageId}.";
        private const string ProfileImageServiceBusyTemplate =
            "Profile image upload rejected for user {UserId}: image processing service is busy.";
        private const string ProfileImageReplacementPersistenceFailureTemplate =
            "Profile image replacement aborted for user {UserId} due to database failure; " +
            "cleaned up orphaned image {ProfileImageId}.";

        private readonly IProfileImageProcessor _profileImageProcessor;
        private readonly IProfileImageStorage _profileImageStorage;
        private readonly IPlayerProfileRepository _playerProfileRepository;
        private readonly IActiveProfileImageLookup _activeProfileImageLookup;
        private readonly IIdentifierGenerator _identifierGenerator;
        private readonly ILoggerService _logger;
        private readonly object[] _accountUpdateLocks =
            Enumerable.Range(0, AccountUpdateLockStripeCount).Select(_ => new object()).ToArray();
        private readonly SemaphoreSlim _uploadSlots =
            new SemaphoreSlim(MaximumConcurrentUploadSlots, MaximumConcurrentUploadSlots);

        public ProfileImageUseCase(ProfileImageDependencyContext dependencies, ILoggerService logger = null)
        {
            _profileImageProcessor = dependencies.ProfileImageProcessor;
            _profileImageStorage = dependencies.ProfileImageStorage;
            _playerProfileRepository = dependencies.PlayerProfileRepository;
            _activeProfileImageLookup = dependencies.ActiveProfileImageLookup;
            _identifierGenerator = dependencies.IdentifierGenerator;
            _logger = logger ?? NullLoggerService.Instance;
        }

        public PlayerProfileImageData ChangeOwnProfileImage(int authenticatedAccountUserId, byte[] imageBytes)
        {
            if (authenticatedAccountUserId <= 0)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.AuthenticationRequired);
            }
            if (!_uploadSlots.Wait(ImmediateSlotWaitMilliseconds))
            {
                _logger.Warning(ProfileImageServiceBusyTemplate, authenticatedAccountUserId);
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageServiceBusy);
            }
            PlayerProfileImageData updatedProfileImage;
            try
            {
                byte[] normalizedProfileImageBytes = _profileImageProcessor.NormalizeProfileImage(imageBytes);
                lock (_accountUpdateLocks[authenticatedAccountUserId % _accountUpdateLocks.Length])
                {
                    updatedProfileImage = PersistProfileImage(authenticatedAccountUserId, normalizedProfileImageBytes);
                    _logger.Information(ProfileImageUpdatedSuccessfullyTemplate, authenticatedAccountUserId,
                        updatedProfileImage.ProfileImageId);
                }
            }
            finally
            {
                _uploadSlots.Release();
            }
            return updatedProfileImage;
        }

        private PlayerProfileImageData PersistProfileImage(int accountUserId, byte[] normalizedImageBytes)
        {
            Guid profileImageId = _identifierGenerator.GenerateGuid();
            _profileImageStorage.SaveProfileImage(profileImageId, normalizedImageBytes);
            Guid previousProfileImageId;
            try
            {
                previousProfileImageId = _playerProfileRepository.ReplaceProfileImage(accountUserId, profileImageId);
            }
            catch (PlayerProfileUnavailableException)
            {
                DiscardUnpersistedProfileImage(accountUserId, profileImageId);
                throw;
            }
            catch (InvalidOperationException)
            {
                DiscardUnpersistedProfileImage(accountUserId, profileImageId);
                throw;
            }
            _profileImageStorage.DeleteProfileImage(previousProfileImageId);
            return new PlayerProfileImageData { ProfileOwnerUserId = accountUserId, ProfileImageId = profileImageId };
        }

        private void DiscardUnpersistedProfileImage(int accountUserId, Guid profileImageId)
        {
            _logger.Warning(ProfileImageReplacementPersistenceFailureTemplate, accountUserId, profileImageId);
            _profileImageStorage.DeleteProfileImage(profileImageId);
        }

        public PlayerProfileImageData[] GetPlayerProfileImages(int[] profileOwnerUserIds)
        {
            if (profileOwnerUserIds == null ||
                profileOwnerUserIds.Length > ProfileImageLimitPolicy.MaximumRequestedPlayers)
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.InvalidImageRequest);
            }
            int[] distinctOwnerIds = profileOwnerUserIds.Where(ownerId => ownerId > 0).Distinct().ToArray();
            return _playerProfileRepository.GetProfileImages(distinctOwnerIds);
        }

        public byte[] GetProfileImage(Guid profileImageId)
        {
            if (profileImageId == Guid.Empty || !_activeProfileImageLookup.IsProfileImageAvailable(profileImageId))
            {
                throw new ProfileImageException(ProfileImageFailureCodeCatalog.ImageNotFound);
            }
            return _profileImageStorage.ReadProfileImage(profileImageId);
        }
    }
}
