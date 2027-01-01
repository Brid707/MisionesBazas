using Model.Services;
using Model.Session;
using ViewModel.Services;

namespace ViewModel.Models
{
    /// <summary>Groups profile-specific image and text adapters at the presentation composition boundary.</summary>
    public sealed class ProfileInteractionDependencyContext
    {
        public AccountCredentialUiContext AccountCredentials { get; set; }

        public IProfileImageCache ProfileImages { get; set; }

        public IPlayerProfileClient PlayerProfileClient { get; set; }

        public IDialogService DialogService { get; set; }

        public ILobbySession LobbySession { get; set; }
    }
}
