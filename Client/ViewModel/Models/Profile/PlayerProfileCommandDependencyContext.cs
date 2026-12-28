using Model.Services;
using Model.Session;
using ViewModel.Services;

namespace ViewModel.Models
{
    public sealed class PlayerProfileCommandDependencyContext
    {
        public IDialogService DialogService { get; set; }

        public IPlayerProfileClient ProfileClient { get; set; }

        public IPlayerProfileNavigation ProfileNavigation { get; set; }

        public IUserSession UserSession { get; set; }

        public ILobbySession LobbySession { get; set; }

        public IAccountAvailability AccountAvailability { get; set; }

        public bool CanGuestsAccessLobby { get; set; }
    }
}
