using System;

namespace Domain
{
    /// <summary>Tracks an account's current infraction cycle and previous temporary chat sanctions.</summary>
    public sealed class ChatAccountInfractionState
    {
        private const int InitialCounterValue = 0;

        public ChatAccountInfractionState()
        {
        }

        public ChatAccountInfractionState(int accumulatedChatInfractionPoints,
            int threateningChatMessageCount = InitialCounterValue,
            int previousTemporaryChatBanCount = InitialCounterValue)
        {
            if (accumulatedChatInfractionPoints < InitialCounterValue)
            {
                throw new ArgumentOutOfRangeException(nameof(accumulatedChatInfractionPoints));
            }

            if (threateningChatMessageCount < InitialCounterValue)
            {
                throw new ArgumentOutOfRangeException(nameof(threateningChatMessageCount));
            }

            if (previousTemporaryChatBanCount < InitialCounterValue)
            {
                throw new ArgumentOutOfRangeException(nameof(previousTemporaryChatBanCount));
            }

            AccumulatedChatInfractionPoints = accumulatedChatInfractionPoints;
            ThreateningChatMessageCount = threateningChatMessageCount;
            PreviousTemporaryChatBanCount = previousTemporaryChatBanCount;
        }

        public int AccumulatedChatInfractionPoints { get; private set; }

        public int ThreateningChatMessageCount { get; private set; }

        public int PreviousTemporaryChatBanCount { get; private set; }

        public bool IsChatAccountPermanentlyBanned { get; private set; }

        public DateTime? ChatAccountBanEndsAtUtc { get; private set; }

        public static ChatAccountInfractionState CreatePermanentlyBanned()
        {
            var state = new ChatAccountInfractionState();
            state.IsChatAccountPermanentlyBanned = true;

            return state;
        }

        public static ChatAccountInfractionState CreateTemporarilyBanned(DateTime banEndsAtUtc)
        {
            var state = new ChatAccountInfractionState();
            state.ChatAccountBanEndsAtUtc = banEndsAtUtc;

            return state;
        }

        public ChatAccountInfractionState RestoreBanState(bool isPermanentlyBanned, DateTime? banEndsAtUtc)
        {
            IsChatAccountPermanentlyBanned = isPermanentlyBanned;
            ChatAccountBanEndsAtUtc = banEndsAtUtc;

            return this;
        }

        public bool IsBannedAt(DateTime evaluatedAtUtc)
        {
            return IsChatAccountPermanentlyBanned || ChatAccountBanEndsAtUtc > evaluatedAtUtc;
        }

        public void ResetExpiredCycle(DateTime evaluatedAtUtc)
        {
            if (ChatAccountBanEndsAtUtc <= evaluatedAtUtc && !IsChatAccountPermanentlyBanned)
            {
                AccumulatedChatInfractionPoints = InitialCounterValue;
                ThreateningChatMessageCount = InitialCounterValue;
                ChatAccountBanEndsAtUtc = null;
            }
        }

        public void ApplyMessageInfraction(ChatInfractionCategory detectedInfractionCategory, DateTime evaluatedAtUtc)
        {
            ResetExpiredCycle(evaluatedAtUtc);

            if (!IsBannedAt(evaluatedAtUtc))
            {
                AccumulatedChatInfractionPoints +=
                    ChatInfractionRules.GetMessageInfractionPoints(detectedInfractionCategory);

                if (detectedInfractionCategory == ChatInfractionCategory.Threat)
                {
                    ThreateningChatMessageCount++;
                }

                if (AccumulatedChatInfractionPoints >= ChatInfractionRules.ChatInfractionPointThreshold)
                {
                    ApplyThresholdSanction(evaluatedAtUtc);
                }
            }
        }

        private void ApplyThresholdSanction(DateTime evaluatedAtUtc)
        {
            bool hasPermanentBanCondition =
                ThreateningChatMessageCount >= ChatInfractionRules.ThreateningChatMessageThresholdForPermanentBan ||
                PreviousTemporaryChatBanCount >= ChatInfractionRules.TemporaryChatBanLimit;

            if (hasPermanentBanCondition)
            {
                IsChatAccountPermanentlyBanned = true;
                ChatAccountBanEndsAtUtc = null;
            }
            else
            {
                PreviousTemporaryChatBanCount++;
                ChatAccountBanEndsAtUtc = evaluatedAtUtc.AddDays(ChatInfractionRules.TemporaryChatBanDurationDays);
            }
        }
    }
}
