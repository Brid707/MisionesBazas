using System;
using System.Collections.Generic;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Domain
{
    /// <summary>
    /// Governs clockwise turn rotation within a trick and the leader assignment for the next trick.
    /// </summary>
    public static class TrickTurnRuleSet
    {
        public static byte GetNextTurnSeat(byte currentSeat, int playerCount)
        {
            return ParticipantSeatRuleSet.GetNextClockwiseSeat(currentSeat, playerCount);
        }

        public static bool IsTrickComplete(IReadOnlyList<TrickCardPlay> trickPlays, int playerCount)
        {
            return trickPlays != null && trickPlays.Count == playerCount;
        }

        public static byte GetNextTrickLeaderSeat(IReadOnlyList<TrickCardPlay> trickPlays, int playerCount)
        {
            TrickCardPlay winningPlay = TrickWinnerResolver.DetermineTrickWinner(trickPlays);
            return winningPlay.Seat;
        }
    }
}
