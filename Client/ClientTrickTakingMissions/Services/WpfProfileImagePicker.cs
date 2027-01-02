using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using Model.Services;
using ProfileImages;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>
    /// Adapts the Windows file selector to asynchronous profile image selection via the Model reader.
    /// </summary>
    public sealed class WpfProfileImagePicker : IProfileImagePicker
    {
        private readonly ILocalProfileImageReader _imageReader;

        public WpfProfileImagePicker(ILocalProfileImageReader imageReader)
        {
            _imageReader = imageReader;
        }

        public async Task<ProfileImageSelection> PickProfileImageAsync()
        {
            OpenFileDialog picker = new OpenFileDialog
            {
                Title = Properties.Langs.Resources.Profile_Dialog_SelectImage,
                Filter = Properties.Langs.Resources.Profile_Filter_ImageFile,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                RestoreDirectory = true,
                CheckFileExists = true,
                Multiselect = false
            };
            ProfileImageSelection profileImageSelection = new ProfileImageSelection();
            if (ShowPicker(picker) == true)
            {
                profileImageSelection = await Task.Run(() => ReadSelectedImage(picker.FileName));
            }

            return profileImageSelection;
        }

        private ProfileImageSelection ReadSelectedImage(string selectedImagePath)
        {
            LocalProfileImageReadResult readResult = _imageReader.ReadImageFile(selectedImagePath);
            ProfileImageFeedback feedback = MapReadStatus(readResult.Status);
            return new ProfileImageSelection
            {
                SelectedProfileImageBytes = readResult.ImageBytes,
                SelectionFeedback = feedback
            };
        }

        private static ProfileImageFeedback MapReadStatus(LocalProfileImageReadStatus status)
        {
            ProfileImageFeedback feedback;
            switch (status)
            {
                case LocalProfileImageReadStatus.EmptyFile:
                    feedback = ProfileImageFeedback.InvalidImageFormat;
                    break;
                case LocalProfileImageReadStatus.SizeExceeded:
                    feedback = ProfileImageFeedback.ImageSizeExceeded;
                    break;
                default:
                    feedback = ProfileImageFeedback.None;
                    break;
            }

            return feedback;
        }
        private static bool? ShowPicker(OpenFileDialog picker)
        {
            try
            {
                return picker.ShowDialog(Application.Current?.MainWindow);
            }
            catch (InvalidOperationException ex)
            {
                throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.OperationFailed, ex);
            }
            catch (Win32Exception ex)
            {
                throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.OperationFailed, ex);
            }
        }
    }
}
