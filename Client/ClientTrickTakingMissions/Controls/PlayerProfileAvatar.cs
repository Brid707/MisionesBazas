using System;
using System.Windows;
using System.Windows.Controls;
using ViewModel.ViewModels;

namespace View.Controls
{
    /// <summary>Displays a shared cached avatar and releases observation when removed from the visual tree.</summary>
    public sealed class PlayerProfileAvatar : ContentControl
    {
        private const string ImageFactoryPropertyName = "ImageFactory";

        public static readonly DependencyProperty ProfileOwnerUserIdProperty = DependencyProperty.Register(
            nameof(ProfileOwnerUserId), typeof(int), typeof(PlayerProfileAvatar),
            new PropertyMetadata(0, OnProfileOwnerChanged));

        /// <summary>
        /// Identifies the inherited image factory that a view container shares with every avatar it hosts.
        /// XAML creates avatars without constructor arguments, so the composition root assigns it to the container.
        /// </summary>
        public static readonly DependencyProperty ImageFactoryProperty = DependencyProperty.RegisterAttached(
            ImageFactoryPropertyName, typeof(Func<int, ProfileImageViewModel>), typeof(PlayerProfileAvatar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

        private ProfileImageViewModel _profileImage;

        public PlayerProfileAvatar()
        {
            SetResourceReference(ContentTemplateProperty, "ProfileAvatarTemplate");
            Loaded += OnAvatarLoaded;
            Unloaded += OnAvatarUnloaded;
        }

        public int ProfileOwnerUserId
        {
            get => (int)GetValue(ProfileOwnerUserIdProperty);
            set => SetValue(ProfileOwnerUserIdProperty, value);
        }

        public static Func<int, ProfileImageViewModel> GetImageFactory(DependencyObject element)
        {
            return (Func<int, ProfileImageViewModel>)element.GetValue(ImageFactoryProperty);
        }

        public static void SetImageFactory(DependencyObject element, Func<int, ProfileImageViewModel> imageFactory)
        {
            element.SetValue(ImageFactoryProperty, imageFactory);
        }

        private static void OnProfileOwnerChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            ((PlayerProfileAvatar)sender).RefreshImageObservation();
        }

        private void OnAvatarLoaded(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, this))
            {
                RefreshImageObservation();
            }
        }

        private void OnAvatarUnloaded(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, this))
            {
                ReleaseImageObservation();
            }
        }

        private void RefreshImageObservation()
        {
            ReleaseImageObservation();
            Func<int, ProfileImageViewModel> createImage = GetImageFactory(this);
            if (IsLoaded && ProfileOwnerUserId > 0 && createImage != null)
            {
                _profileImage = createImage(ProfileOwnerUserId);
                Content = _profileImage;
            }
        }

        private void ReleaseImageObservation()
        {
            _profileImage?.Dispose();
            _profileImage = null;
            Content = null;
        }
    }
}
