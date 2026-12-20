using System.Collections.Generic;
using System.Linq;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;

namespace TrickTakingMissions.Rules.Rules
{
    /// <summary>
    /// Enforces the follow-suit invariants when validating candidate plays and computing playable cards.
    /// </summary>
    public static class TrickFollowSuitRuleSet
    {
        private const int MinimumPlayerCount = 3;
        private const int MaximumPlayerCount = 4;

        public static TrickPlayValidationResult ValidatePlay(TrickPlayContext trickPlayContext)
        {
            TrickPlayRejectionReason rejectionReason = GetRejectionReason(trickPlayContext);
            TrickPlayValidationResult validationResult = rejectionReason == TrickPlayRejectionReason.None
                ? TrickPlayValidationResult.Allow()
                : TrickPlayValidationResult.Reject(rejectionReason);

            return validationResult;
        }

        public static IReadOnlyList<int> GetPlayableCards(IReadOnlyList<Card> playerHandCards,
            IReadOnlyList<TrickCardPlay> currentTrickPlayedCards)
        {
            List<int> playableCardIds = new List<int>();

            if (playerHandCards != null)
            {
                TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(currentTrickPlayedCards);
                bool shouldFollowLeadSuit = leadPlay != null && HasCardOfSuit(playerHandCards, leadPlay.Card.Suit);

                foreach (Card card in playerHandCards)
                {
                    if (!shouldFollowLeadSuit || card.Suit == leadPlay.Card.Suit || card.Suit == CardSuit.Special)
                    {
                        playableCardIds.Add(card.IdCard);
                    }
                }
            }

            return playableCardIds.AsReadOnly();
        }

        private static TrickPlayRejectionReason GetRejectionReason(TrickPlayContext context)
        {
            TrickPlayRejectionReason rejectionReason = TrickPlayRejectionReason.None;
            if (!IsContextValid(context))
            {
                rejectionReason = TrickPlayRejectionReason.InvalidPlayContext;
            }
            else if (context.CurrentTrickPlayedCards.Count >= context.PlayerCount)
            {
                rejectionReason = TrickPlayRejectionReason.TrickAlreadyCompleted;
            }
            else if (context.PlayerSeat != context.CurrentTurnSeat)
            {
                rejectionReason = TrickPlayRejectionReason.NotPlayerTurn;
            }
            else if (!IsCardInHand(context.PlayerHandCards, context.CandidateCard))
            {
                rejectionReason = TrickPlayRejectionReason.CardNotInHand;
            }
            else if (IsFollowSuitViolated(context))
            {
                rejectionReason = TrickPlayRejectionReason.MustFollowLeadSuit;
            }
            return rejectionReason;
        }

        private static bool IsContextValid(TrickPlayContext context)
        {
            return context != null
                && context.PlayerHandCards != null
                && context.CurrentTrickPlayedCards != null
                && context.CandidateCard != null
                && context.PlayerCount >= MinimumPlayerCount
                && context.PlayerCount <= MaximumPlayerCount;
        }

        private static bool IsCardInHand(IReadOnlyList<Card> playerHandCards, Card candidateCard)
        {
            bool isCardInHand = false;
            int cardIndex = 0;

            while (!isCardInHand && cardIndex < playerHandCards.Count)
            {
                isCardInHand = playerHandCards[cardIndex].IdCard == candidateCard.IdCard;
                cardIndex++;
            }

            return isCardInHand;
        }

        private static bool IsFollowSuitViolated(TrickPlayContext context)
        {
            bool isFollowSuitViolated = false;
            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(context.CurrentTrickPlayedCards);

            if (leadPlay != null)
            {
                CardSuit leadSuit = leadPlay.Card.Suit;
                isFollowSuitViolated = context.CandidateCard.Suit != leadSuit
                    && context.CandidateCard.Suit != CardSuit.Special
                    && HasCardOfSuit(context.PlayerHandCards, leadSuit);
            }

            return isFollowSuitViolated;
        }

        private static bool HasCardOfSuit(IReadOnlyList<Card> playerHandCards, CardSuit suit)
        {
            bool hasCardOfSuit = false;
            int cardIndex = 0;

            while (!hasCardOfSuit && cardIndex < playerHandCards.Count)
            {
                hasCardOfSuit = playerHandCards[cardIndex].Suit == suit;
                cardIndex++;
            }

            return hasCardOfSuit;
        }
    }
}
