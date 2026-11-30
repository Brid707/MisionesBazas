using System;

namespace Domain
{
    public static class ParticipantSeatRules
    {
        public static byte GetNextClockwiseSeat(byte currentSeat, int playerCount)
        {
            return (byte)((currentSeat + 1) % playerCount);
        }
    }
}
