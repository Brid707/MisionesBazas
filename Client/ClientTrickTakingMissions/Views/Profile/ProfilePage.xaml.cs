using System.Windows;
using System.Windows.Controls;

using Model.Services;
using View.Services;
using ViewModel.Models;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for displaying and managing user profile information following the MVVM pattern.
    /// </summary>
    public partial class ProfilePage : Page
    {
        private readonly ProfileViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfilePage"/> class with default UI services.
        /// </summary>
        public ProfilePage()
            : this(new ProfileViewModel(
                ClientLoggingRuntime.CreateNavigationLogging<ProfileViewModel>(),
                new WpfProfileImagePicker(),
                new ProfileInteractionDependencies
                {
                    AccountCredentials = ClientLoggingRuntime.CreateAccountCredentialServices(),
                    ProfileImages = ((App)System.Windows.Application.Current).ProfileImages,
                    PlayerProfileClient = new PlayerProfileClient(
                        ClientLoggingRuntime.CreateLogger<PlayerProfileClient>())
                }))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ProfilePage"/> class with an injected ViewModel.
        /// </summary>
        /// <param name="viewModel">The ViewModel instance to bind to this view.</param>
        public ProfilePage(ProfileViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;
            Loaded += OnProfileLoaded;
            Unloaded += OnProfileUnloaded;
        }

        private void OnProfileLoaded(object sender, RoutedEventArgs e)
        {
            _viewModel.ActivateProfileImage();
            _viewModel.BiographyEditor.ReloadProfileCommand.Execute(null);
        }

        private void OnProfileUnloaded(object sender, RoutedEventArgs e)
        {
            _viewModel.DeactivateProfileImage();
        }
    }
}
