using ViewModel.Constants;

namespace ViewModel.ViewModels
{
    /// <summary>Groups the public data of the participant who played a card.</summary>
    public sealed class PlayedCardOwner
    {
        public PlayedCardOwner(string username, MatchTablePosition tablePosition, LobbyPlayerItemViewModel player)
        {
            Username = username;
            TablePosition = tablePosition;
            Player = player;
        }

        public string Username { get; }

        public MatchTablePosition TablePosition { get; }

        public LobbyPlayerItemViewModel Player { get; }
    }
}
