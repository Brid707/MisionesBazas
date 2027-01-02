using ViewModel.Constants;

namespace ViewModel.ViewModels
{
    /// <summary>Associates a public played card with the participant name shown at the table.</summary>
    public sealed class PlayedCardViewModel
    {
        public PlayedCardViewModel(int cardId, PlayedCardOwner owner)
        {
            CardId = cardId;
            TablePosition = owner.TablePosition;
            PlayerUsername = owner.Username;
            Player = owner.Player;
        }

        public MatchTablePosition TablePosition { get; }
        public int CardId { get; }
        public string PlayerUsername { get; }
        public LobbyPlayerItemViewModel Player { get; }
    }
}
