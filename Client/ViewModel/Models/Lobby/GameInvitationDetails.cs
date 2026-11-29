namespace ViewModel.Models
{
    /// <summary>
    /// Groups game invitation metadata passed to <see cref="ViewModels.GameInvitationItemViewModel"/>
    /// without exceeding three constructor parameters.
    /// </summary>
    public sealed class GameInvitationDetails
    {
        public int SenderUserId { get; set; }

        public string SenderUsername { get; set; }

        public string LobbyCode { get; set; }

        public byte TargetMissionCount { get; set; }

        public int CurrentPlayerCount { get; set; }

        public byte PlayerLimit { get; set; }
    }
}
