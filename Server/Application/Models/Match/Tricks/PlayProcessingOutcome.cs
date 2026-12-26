using System;

namespace Application.Models
{
    internal sealed class PlayProcessingOutcome
    {
        private const string AcceptedWithRejectionMessage =
            "An accepted card play decision cannot declare a rejection reason.";
        private const string RejectedWithoutReasonMessage =
            "A rejected card play decision must declare a non-None rejection reason.";
        private const string RejectedWithGrantMessage =
            "A rejected card play decision cannot carry a pending experience grant.";

        private PlayProcessingOutcome(CardPlayDecision decision, MissionExperienceGrantRequest pendingExperienceGrant)
        {
            Decision = decision;
            PendingExperienceGrant = pendingExperienceGrant;
        }

        public CardPlayDecision Decision { get; }

        public MissionExperienceGrantRequest PendingExperienceGrant { get; }

        public static PlayProcessingOutcome CreateFromDecision(CardPlayDecision decision)
        {
            return CreateEvaluated(decision, null);
        }

        public static PlayProcessingOutcome CreateEvaluated(CardPlayDecision decision,
            MissionExperienceGrantRequest pendingExperienceGrant = null)
        {
            if (decision == null)
            {
                throw new ArgumentNullException(nameof(decision));
            }

            if (!Enum.IsDefined(typeof(MatchRejectionReason), decision.RejectionReason))
            {
                throw new ArgumentOutOfRangeException(nameof(decision));
            }

            if (decision.IsAccepted && decision.RejectionReason != MatchRejectionReason.None)
            {
                throw new ArgumentException(AcceptedWithRejectionMessage, nameof(decision));
            }

            if (!decision.IsAccepted && decision.RejectionReason == MatchRejectionReason.None)
            {
                throw new ArgumentException(RejectedWithoutReasonMessage, nameof(decision));
            }

            if (pendingExperienceGrant != null && !decision.IsAccepted)
            {
                throw new ArgumentException(RejectedWithGrantMessage, nameof(pendingExperienceGrant));
            }

            return new PlayProcessingOutcome(decision, pendingExperienceGrant);
        }
    }
}
