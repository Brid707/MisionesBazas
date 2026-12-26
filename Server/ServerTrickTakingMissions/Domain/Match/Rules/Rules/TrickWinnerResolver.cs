using System;
using System.Collections.Generic;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Domain
{
    /// <summary>
    /// Determines the winning play of a completed trick according to lead suit and special card hierarchy rules.
    /// </summary>
    public static class TrickWinnerResolver
    {
        /// <summary>
        /// Resolves the winning card play among all plays submitted in the current trick.
        /// </summary>
        /// <param name="trickPlays">The ordered plays submitted during the trick.</param>
        /// <returns>The <see cref="TrickCardPlay"/> that won the trick.</returns>
        public static TrickCardPlay DetermineTrickWinner(IReadOnlyList<TrickCardPlay> trickPlays)
        {
            TrickCardPlay leadPlay = LeadCardResolver.GetLeadPlay(trickPlays);
            CardSuit leadSuit = leadPlay.Card.Suit;
            TrickCardPlay winningPlay = leadPlay;

            foreach (TrickCardPlay trickPlay in trickPlays)
            {
                if (IsChallengerWinning(trickPlay.Card, winningPlay.Card, leadSuit))
                {
                    winningPlay = trickPlay;
                }
            }

            return winningPlay;
        }

        private static bool IsChallengerWinning(Card challengerCard, Card currentWinnerCard, CardSuit leadSuit)
        {
            bool isChallengerSpecial = challengerCard.Suit == CardSuit.Special;
            bool isCurrentWinnerSpecial = currentWinnerCard.Suit == CardSuit.Special;
            bool isChallengerWinning;

            if (isChallengerSpecial && isCurrentWinnerSpecial)
            {
                isChallengerWinning = challengerCard.SpecialSymbol > currentWinnerCard.SpecialSymbol;
            }
            else if (isChallengerSpecial || isCurrentWinnerSpecial)
            {
                isChallengerWinning = isChallengerSpecial;
            }
            else
            {
                isChallengerWinning = challengerCard.Suit == leadSuit
                    && challengerCard.Number > currentWinnerCard.Number;
            }

            return isChallengerWinning;
        }
    }
}
