using System;
using TrickTakingMissions.Rules.Enums;

namespace Domain
{
    /// <summary>
    /// Governs special preparation rules for late-campaign missions, including Mission 46 Heart capture target
    /// resolution and Mission 50 trick distribution assignment.
    /// </summary>
    public static class FinalMissionSpecialPreparationPolicy
    {
        /// <summary>
        /// Determines whether the mission captain can assign the Mission 50 trick distribution roles.
        /// </summary>
        /// <param name="context">The Mission 50 trick distribution assignment context.</param>
        /// <returns>True if the acting captain and selected distribution seats satisfy Mission 50 rules.</returns>
        public static bool CanAssignTrickDistribution(MissionTrickDistributionContext context)
        {
            return context?.Attempt != null && context.Definition?.SpecialRule ==
                SpecialMissionRuleType.M50_SplitTrickWinsDistribution &&
                context.Attempt.Phase == MissionAttemptPhase.RoleAndPreparation &&
                context.ActingParticipantSeat == context.Attempt.CaptainSeat &&
                    HasDistinctValidDistributionSeats(context);
        }

        private static bool HasDistinctValidDistributionSeats(MissionTrickDistributionContext context)
        {
            int participantCount = context.Attempt.PlayerCount;
            return context.FirstFourTricksWinnerSeat >= 0 && context.FirstFourTricksWinnerSeat < participantCount &&
                context.LastTrickWinnerSeat >= 0 && context.LastTrickWinnerSeat < participantCount &&
                context.FirstFourTricksWinnerSeat != context.LastTrickWinnerSeat;
        }

        /// <summary>
        /// Applies the Mission 50 trick distribution seats and transitions the attempt to trick play.
        /// </summary>
        /// <param name="context">The validated trick distribution assignment context.</param>
        /// <returns>An updated <see cref="MissionAttemptState"/> ready for trick play.</returns>
        public static MissionAttemptState AssignTrickDistribution(MissionTrickDistributionContext context)
        {
            MissionRoleConfiguration roles = context.Attempt.RoleConfig ?? MissionRoleConfiguration.Default;
            return context.Attempt with
            {
                RoleConfig = roles with
                {
                    FirstFourTricksWinnerSeat = (byte)context.FirstFourTricksWinnerSeat,
                    LastTrickWinnerSeat = (byte)context.LastTrickWinnerSeat
                },
                Phase = MissionAttemptPhase.PlayingTricks
            };
        }

        /// <summary>
        /// Resolves the participant seat required to capture all Heart cards once the Heart 9 owner is identified.
        /// </summary>
        /// <param name="roles">The active mission role configuration.</param>
        /// <param name="participantCount">The total number of seated participants.</param>
        /// <returns>The seat immediately clockwise from the Heart 9 owner, or null if unidentified.</returns>
        public static byte? GetRequiredHeartCaptureSeat(MissionRoleConfiguration roles, int participantCount)
        {
            byte? requiredSeat = null;
            if (roles?.HeartNineOwnerSeat.HasValue == true)
            {
                requiredSeat = ParticipantSeatRuleSet.GetNextClockwiseSeat(roles.HeartNineOwnerSeat.Value,
                    participantCount);
            }
            return requiredSeat;
        }
    }
}
