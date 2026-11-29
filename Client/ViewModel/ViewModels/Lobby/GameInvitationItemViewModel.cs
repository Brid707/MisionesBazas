using System;
using System.Globalization;
using ViewModel.Base;
using ViewModel.Models;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// Presentation model representing a pending match invitation inside the social sidebar.
    /// </summary>
    public sealed class GameInvitationItemViewModel : ViewModelBase
    {
        private const string PlayersCountFormat = "{0}/{1}";

        public GameInvitationItemViewModel(GameInvitationDetails invitationDetails)
        {
            if (invitationDetails == null)
            {
                throw new ArgumentNullException(nameof(invitationDetails));
            }

            SenderUserId = invitationDetails.SenderUserId;
            SenderUsername = invitationDetails.SenderUsername ?? string.Empty;
            LobbyCode = invitationDetails.LobbyCode ?? string.Empty;
            TargetMissionCount = invitationDetails.TargetMissionCount;
            CurrentPlayerCount = invitationDetails.CurrentPlayerCount;
            PlayerLimit = invitationDetails.PlayerLimit;
            PlayersCountDisplay = string.Format(CultureInfo.InvariantCulture, PlayersCountFormat,
                CurrentPlayerCount, PlayerLimit);
        }

        public int SenderUserId { get; }

        public string SenderUsername { get; }

        public string LobbyCode { get; }

        public byte TargetMissionCount { get; }

        public int CurrentPlayerCount { get; }

        public byte PlayerLimit { get; }

        public string PlayersCountDisplay { get; }
    }
}
