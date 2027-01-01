using Model.Services;
using Model.Session;
using ViewModel.Services;

namespace ViewModel.Models
{
    /// <summary>Groups the deletion adapter, active sessions and navigation for the confirmation dialog.</summary>
    public sealed class AccountDeletionUiDependencyContext
    {
        public IAccountDeletionClient Client { get; set; }

        public IUserSession UserSession { get; set; }

        public IFriendshipSession FriendshipSession { get; set; }

        public ILobbySession LobbySession { get; set; }

        public IAccountExitNavigation Navigation { get; set; }

        public IDialogService DialogService { get; set; }
    }
}
