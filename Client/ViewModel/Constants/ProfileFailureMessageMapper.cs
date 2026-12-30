using System.Collections.Generic;
using Model.PlayerProfileService;
using Model.Services;
using ViewModel.Services;

namespace ViewModel.Constants
{
    /// <summary>
    /// Maps profile and profile-image failures to dialog message codes and severity categories.
    /// </summary>
    internal static class ProfileFailureMessageMapper
    {
        private static readonly Dictionary<PlayerProfileTransportErrorKind, int> TransportErrorCodes =
            new Dictionary<PlayerProfileTransportErrorKind, int>
            {
                { PlayerProfileTransportErrorKind.ConnectionFailed, MessageCode.ProfileConnectionFailed },
                { PlayerProfileTransportErrorKind.ConnectionTimeout, MessageCode.ProfileConnectionTimeout },
                {
                    PlayerProfileTransportErrorKind.ClientConfigurationInvalid,
                    MessageCode.ProfileClientConfigurationInvalid
                }
            };

        private static readonly Dictionary<PlayerProfileFailureReason, int> ProfileFailureCodes =
            new Dictionary<PlayerProfileFailureReason, int>
            {
                { PlayerProfileFailureReason.AccessDenied, MessageCode.ProfileAccessDenied },
                { PlayerProfileFailureReason.InvalidBiography, MessageCode.ProfileInvalidBiography },
                { PlayerProfileFailureReason.ProfileNotFound, MessageCode.ProfileNotFound },
                { PlayerProfileFailureReason.ProfileUnavailable, MessageCode.ProfileUnavailable }
            };

        private static readonly Dictionary<ProfileImageFeedback, int> ImageFeedbackErrorCodes =
            new Dictionary<ProfileImageFeedback, int>
            {
                { ProfileImageFeedback.ImageSizeExceeded, MessageCode.ProfileImageSizeExceeded },
                { ProfileImageFeedback.InvalidImageFormat, MessageCode.ProfileImageInvalidFormat },
                { ProfileImageFeedback.ImageDimensionsExceeded, MessageCode.ProfileImageDimensionsExceeded },
                { ProfileImageFeedback.AuthenticationRequired, MessageCode.ProfileImageAuthenticationRequired },
                { ProfileImageFeedback.ImageServiceBusy, MessageCode.ProfileImageServiceBusy },
                { ProfileImageFeedback.ImageFileUnavailable, MessageCode.ProfileImageFileUnavailable },
                { ProfileImageFeedback.ImageStorageUnavailable, MessageCode.ProfileImageStorageUnavailable },
                { ProfileImageFeedback.ImageConnectionUnavailable, MessageCode.ProfileImageConnectionUnavailable },
                { ProfileImageFeedback.InvalidImageRequest, MessageCode.ProfileImageOperationFailed },
                { ProfileImageFeedback.ImageNotFound, MessageCode.ProfileImageOperationFailed },
                { ProfileImageFeedback.InvalidStoredImage, MessageCode.ProfileImageOperationFailed },
                { ProfileImageFeedback.OperationFailed, MessageCode.ProfileImageOperationFailed }
            };

        private static readonly HashSet<int> WarningMessageCodes = new HashSet<int>
        {
            MessageCode.ProfileInvalidBiography,
            MessageCode.ProfileNotFound,
            MessageCode.ProfileSaveUnconfirmed,
            MessageCode.ProfileImageSizeExceeded,
            MessageCode.ProfileImageInvalidFormat,
            MessageCode.ProfileImageDimensionsExceeded,
            MessageCode.ProfileImageFileUnavailable
        };

        /// <summary>Resolves the dialog message code describing a failed profile client response.</summary>
        /// <param name="result">The failed response returned by <see cref="IPlayerProfileClient"/>.</param>
        /// <returns>The <see cref="MessageCode"/> corresponding to the failure.</returns>
        public static int ResolveProfileFailureCode(PlayerProfileClientResult result)
        {
            int messageCode = MessageCode.ProfileUnavailable;
            if (result != null)
            {
                if (result.IsSaveUnconfirmed)
                {
                    messageCode = MessageCode.ProfileSaveUnconfirmed;
                }
                else if (TransportErrorCodes.TryGetValue(result.TransportErrorKind, out int transportCode))
                {
                    messageCode = transportCode;
                }
                else if (result.FailureReason.HasValue &&
                    ProfileFailureCodes.TryGetValue(result.FailureReason.Value, out int reasonCode))
                {
                    messageCode = reasonCode;
                }
            }

            return messageCode;
        }

        /// <summary>Resolves the dialog message code for a failed profile image selection or upload.</summary>
        /// <param name="feedback">The profile image feedback value.</param>
        /// <returns>The <see cref="MessageCode"/> for an error feedback, or <see cref="MessageCode.None"/>.</returns>
        public static int ResolveImageErrorCode(ProfileImageFeedback feedback)
        {
            return ImageFeedbackErrorCodes.TryGetValue(feedback, out int messageCode)
                ? messageCode
                : MessageCode.None;
        }

        /// <summary>Determines whether the supplied profile dialog code represents a user warning.</summary>
        /// <param name="messageCode">The resolved profile dialog code.</param>
        /// <returns><see langword="true"/> for warning-level notices; <see langword="false"/> for errors.</returns>
        public static bool IsWarningLevel(int messageCode)
        {
            return WarningMessageCodes.Contains(messageCode);
        }

        /// <summary>Displays the dialog corresponding to a failed profile service response.</summary>
        /// <param name="dialogService">The dialog service used to display the modal notice.</param>
        /// <param name="result">The failed response returned by <see cref="IPlayerProfileClient"/>.</param>
        public static void ShowProfileFailure(IDialogService dialogService, PlayerProfileClientResult result)
        {
            if (dialogService != null)
            {
                ShowNotice(dialogService, ResolveProfileFailureCode(result));
            }
        }

        /// <summary>Displays the dialog corresponding to a failed profile image selection or upload.</summary>
        /// <param name="dialogService">The dialog service used to display the modal notice.</param>
        /// <param name="feedback">The profile image feedback value.</param>
        public static void ShowImageError(IDialogService dialogService, ProfileImageFeedback feedback)
        {
            int messageCode = ResolveImageErrorCode(feedback);
            if (dialogService != null && messageCode != MessageCode.None)
            {
                ShowNotice(dialogService, messageCode);
            }
        }

        private static void ShowNotice(IDialogService dialogService, int messageCode)
        {
            if (IsWarningLevel(messageCode))
            {
                dialogService.ShowWarning(messageCode);
            }
            else
            {
                dialogService.ShowError(messageCode);
            }
        }
    }
}
