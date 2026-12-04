using Model.Session;
using ViewModel.Services;

namespace ViewModel.Models
{
    public sealed class PlayerProfileCommandDependencies
    {
        public IPlayerProfileNavigation ProfileNavigation { get; set; }

        public IUserSession UserSession { get; set; }

        public ILobbySession LobbySession { get; set; }

        public bool CanGuestsAccessLobby { get; set; }
    }
}
