using System;

namespace Domain
{
    /// <summary>
    /// Defines pure domain rules for mission experience rewards and level progression thresholds.
    /// </summary>
    public static class MissionExperienceRules
    {
        public const int BaseMissionXp = 100;
        public const int MissionNumberStepXp = 10;
        public const int AttemptPenaltyXp = 20;
        public const int MinimumMissionXp = 25;
        public const int XpPerLevel = 2000;

        private const int FirstLevel = 1;
        private const long MinimumTotalXp = 0;

        /// <summary>
        /// Calculates the base experience reward for a mission before attempt penalties.
        /// </summary>
        /// <param name="missionNumber">The mission catalog number (1 through 50).</param>
        /// <returns>The base experience points for the specified mission.</returns>
        public static int CalculateBaseMissionXp(int missionNumber)
        {
            if (missionNumber < MissionProgressionRules.MinimumMissionNumber ||
                missionNumber > MissionProgressionRules.MaximumMissionNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(missionNumber));
            }

            int missionOffset = missionNumber - MissionProgressionRules.MinimumMissionNumber;
            return BaseMissionXp + (missionOffset * MissionNumberStepXp);
        }

        /// <summary>
        /// Calculates the experience awarded upon completing a mission given its attempt count.
        /// </summary>
        /// <param name="missionNumber">The completed mission number (1 through 50).</param>
        /// <param name="attemptNumber">The total attempts taken, including distress signal penalties.</param>
        /// <returns>The final experience points awarded per eligible participant, clamped at the minimum floor.</returns>
        public static int CalculateMissionXp(int missionNumber, int attemptNumber)
        {
            if (attemptNumber < MissionProgressionRules.InitialAttemptNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(attemptNumber));
            }

            int baseXp = CalculateBaseMissionXp(missionNumber);
            long extraAttempts = (long)attemptNumber - MissionProgressionRules.InitialAttemptNumber;
            long adjustedXp = baseXp - (extraAttempts * AttemptPenaltyXp);
            int finalXp = adjustedXp <= MinimumMissionXp ? MinimumMissionXp : (int)adjustedXp;

            return finalXp;
        }

        /// <summary>
        /// Computes level and in-level progress matching <c>dbo.usp_Experience_GetLeaderboard</c>.
        /// </summary>
        /// <param name="totalXp">The player's total accumulated experience points.</param>
        /// <returns>The computed level progression snapshot.</returns>
        public static PlayerLevelProgress CalculateLevelProgress(long totalXp)
        {
            if (totalXp < MinimumTotalXp)
            {
                throw new ArgumentOutOfRangeException(nameof(totalXp));
            }

            long xpInLevel = totalXp % XpPerLevel;
            long levelValue = (totalXp / XpPerLevel) + FirstLevel;
            int level = levelValue > int.MaxValue ? int.MaxValue : (int)levelValue;

            return new PlayerLevelProgress
            {
                TotalXp = totalXp,
                Level = level,
                XpInLevel = xpInLevel,
                RemainingXp = XpPerLevel - xpInLevel
            };
        }
    }
}
