using System;

namespace Domain
{
    /// <summary>
    /// Calculates clockwise participant seat rotation within an active match.
    /// </summary>
    public static class ParticipantSeatRuleSet
    {
        /// <summary>
        /// Resolves the next zero-based participant seat index in clockwise order.
        /// </summary>
        /// <param name="currentSeat">The current participant seat index.</param>
        /// <param name="playerCount">The total number of seated participants.</param>
        /// <returns>The next clockwise seat index wrapped modulo <paramref name="playerCount"/>.</returns>
        public static byte GetNextClockwiseSeat(byte currentSeat, int playerCount)
        {
            return (byte)((currentSeat + 1) % playerCount);
        }
    }
}
