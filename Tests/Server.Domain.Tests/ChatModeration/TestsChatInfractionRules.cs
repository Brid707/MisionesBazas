using System;

using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.ChatModeration
{
    [TestFixture]
    public sealed class TestsChatInfractionRules
    {
        private const int ZeroCount = 0;
        private const int SingleIncrement = 1;
        private const int TwoThreatsCount = 2;
        private const int ActiveCyclePoints = 9;
        private const int OnePointBelowThreshold = ChatInfractionRules.ChatInfractionPointThreshold - 1;
        private const int ThreePointsBelowThreshold =
            ChatInfractionRules.ChatInfractionPointThreshold
            - ChatInfractionRules.ThreateningChatMessageInfractionPoints;
        private const int OneSecondOffset = 1;
        private const int OneHourOffset = 1;

        private static readonly DateTime ReferenceUtc = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void IsAccountBanned_CleanAccountState_ReturnsFalse()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState();

            bool isBanned = ChatInfractionRules.IsAccountBanned(state, ReferenceUtc);

            Assert.That(isBanned, Is.False);
        }

        [Test]
        public void IsAccountBanned_PermanentlyBannedAccount_ReturnsTrue()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                IsChatAccountPermanentlyBanned = true
            };

            bool isBanned = ChatInfractionRules.IsAccountBanned(state, ReferenceUtc);

            Assert.That(isBanned, Is.True);
        }

        [Test]
        public void IsAccountBanned_ActiveTemporaryBan_ReturnsTrue()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddSeconds(OneSecondOffset)
            };

            bool isBanned = ChatInfractionRules.IsAccountBanned(state, ReferenceUtc);

            Assert.That(isBanned, Is.True);
        }

        [Test]
        public void IsAccountBanned_TemporaryBanAtExactExpirationBoundary_ReturnsFalse()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                ChatAccountBanEndsAtUtc = ReferenceUtc
            };

            bool isBanned = ChatInfractionRules.IsAccountBanned(state, ReferenceUtc);

            Assert.That(isBanned, Is.False);
        }

        [Test]
        public void IsAccountBanned_ExpiredTemporaryBan_ReturnsFalse()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddSeconds(-OneSecondOffset)
            };

            bool isBanned = ChatInfractionRules.IsAccountBanned(state, ReferenceUtc);

            Assert.That(isBanned, Is.False);
        }

        [Test]
        public void ResetExpiredCycle_ExpiredTemporaryBan_ResetsAccumulatedPointsToZero()
        {
            ChatAccountInfractionState state = CreateExpiredTemporaryBanState();

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void ResetExpiredCycle_ExpiredTemporaryBan_ResetsThreatCountToZero()
        {
            ChatAccountInfractionState state = CreateExpiredTemporaryBanState();

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.ThreateningChatMessageCount, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void ResetExpiredCycle_ExpiredTemporaryBan_ClearsBanEndTimestamp()
        {
            ChatAccountInfractionState state = CreateExpiredTemporaryBanState();

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.ChatAccountBanEndsAtUtc, Is.Null);
        }

        [Test]
        public void ResetExpiredCycle_ExpiredTemporaryBan_PreservesPreviousTemporaryBanCount()
        {
            ChatAccountInfractionState state = CreateExpiredTemporaryBanState();

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.PreviousTemporaryChatBanCount, Is.EqualTo(SingleIncrement));
        }

        [Test]
        public void ResetExpiredCycle_ActiveTemporaryBan_PreservesAccumulatedPoints()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ChatInfractionRules.ChatInfractionPointThreshold,
                ThreateningChatMessageCount = SingleIncrement,
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddHours(OneHourOffset)
            };

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints,
                Is.EqualTo(ChatInfractionRules.ChatInfractionPointThreshold));
        }

        [Test]
        public void ResetExpiredCycle_NoBanEndTimestamp_PreservesAccumulatedPoints()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ActiveCyclePoints,
                ChatAccountBanEndsAtUtc = null
            };

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints, Is.EqualTo(ActiveCyclePoints));
        }

        [Test]
        public void ResetExpiredCycle_PermanentlyBannedWithPastTimestamp_PreservesAccumulatedPoints()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ChatInfractionRules.ChatInfractionPointThreshold,
                IsChatAccountPermanentlyBanned = true,
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddHours(-OneHourOffset)
            };

            ChatInfractionRules.ResetExpiredCycle(state, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints,
                Is.EqualTo(ChatInfractionRules.ChatInfractionPointThreshold));
        }

        [TestCase(ChatInfractionCategory.None, ZeroCount)]
        [TestCase(ChatInfractionCategory.Profanity, ChatInfractionRules.ProfaneChatMessageInfractionPoints)]
        [TestCase(ChatInfractionCategory.Threat, ChatInfractionRules.ThreateningChatMessageInfractionPoints)]
        public void GetMessageInfractionPoints_KnownCategory_ReturnsExpectedWeight(ChatInfractionCategory category,
            int expectedPoints)
        {
            ChatInfractionCategory evaluatedCategory = category;

            int infractionPoints = ChatInfractionRules.GetMessageInfractionPoints(evaluatedCategory);

            Assert.That(infractionPoints, Is.EqualTo(expectedPoints));
        }

        [Test]
        public void ApplyMessageInfraction_ProfanityBelowThreshold_AddsProfanityPoints()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState();

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints,
                Is.EqualTo(ChatInfractionRules.ProfaneChatMessageInfractionPoints));
        }

        [Test]
        public void ApplyMessageInfraction_ProfanityBelowThreshold_LeavesThreatCountUnchanged()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState();

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.ThreateningChatMessageCount, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void ApplyMessageInfraction_ThreatBelowThreshold_AddsThreatPoints()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState();

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints,
                Is.EqualTo(ChatInfractionRules.ThreateningChatMessageInfractionPoints));
        }

        [Test]
        public void ApplyMessageInfraction_ThreatBelowThreshold_IncrementsThreatCount()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState();

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.ThreateningChatMessageCount, Is.EqualTo(SingleIncrement));
        }

        [Test]
        public void ApplyMessageInfraction_NoneCategory_LeavesPointsUnchanged()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ActiveCyclePoints
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.None, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints, Is.EqualTo(ActiveCyclePoints));
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdFirstTime_IncrementsTemporaryBanCount()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = OnePointBelowThreshold
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.PreviousTemporaryChatBanCount, Is.EqualTo(SingleIncrement));
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdFirstTime_SetsSevenDayBanExpiration()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = OnePointBelowThreshold
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.ChatAccountBanEndsAtUtc,
                Is.EqualTo(ReferenceUtc.AddDays(ChatInfractionRules.TemporaryChatBanDurationDays)));
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdFirstTime_DoesNotApplyPermanentBan()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = OnePointBelowThreshold
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.IsChatAccountPermanentlyBanned, Is.False);
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdWithThirdThreat_AppliesPermanentBan()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ThreePointsBelowThreshold,
                ThreateningChatMessageCount = TwoThreatsCount
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.IsChatAccountPermanentlyBanned, Is.True);
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdWithThirdThreat_ClearsTemporaryBanExpiration()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ThreePointsBelowThreshold,
                ThreateningChatMessageCount = TwoThreatsCount
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.ChatAccountBanEndsAtUtc, Is.Null);
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdWithThirdThreat_LeavesTemporaryBanCountUnchanged()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ThreePointsBelowThreshold,
                ThreateningChatMessageCount = TwoThreatsCount
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.PreviousTemporaryChatBanCount, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void ApplyMessageInfraction_ReachingThresholdAtTemporaryBanLimit_AppliesPermanentBan()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = OnePointBelowThreshold,
                PreviousTemporaryChatBanCount = ChatInfractionRules.TemporaryChatBanLimit
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.IsChatAccountPermanentlyBanned, Is.True);
        }

        [Test]
        public void ApplyMessageInfraction_AccountWithActiveTemporaryBan_DoesNotAddPoints()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ChatInfractionRules.ChatInfractionPointThreshold,
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddHours(OneHourOffset)
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints,
                Is.EqualTo(ChatInfractionRules.ChatInfractionPointThreshold));
        }

        [Test]
        public void ApplyMessageInfraction_PermanentlyBannedAccount_DoesNotIncrementThreatCount()
        {
            ChatAccountInfractionState state = new ChatAccountInfractionState
            {
                IsChatAccountPermanentlyBanned = true,
                ThreateningChatMessageCount = SingleIncrement
            };

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Threat, ReferenceUtc);

            Assert.That(state.ThreateningChatMessageCount, Is.EqualTo(SingleIncrement));
        }

        [Test]
        public void ApplyMessageInfraction_ExpiredTemporaryBan_StartsNewCycleFromNewInfractionPoints()
        {
            ChatAccountInfractionState state = CreateExpiredTemporaryBanState();

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.AccumulatedChatInfractionPoints,
                Is.EqualTo(ChatInfractionRules.ProfaneChatMessageInfractionPoints));
        }

        [Test]
        public void ApplyMessageInfraction_ExpiredTemporaryBan_ClearsExpiredBanTimestamp()
        {
            ChatAccountInfractionState state = CreateExpiredTemporaryBanState();

            ChatInfractionRules.ApplyMessageInfraction(state, ChatInfractionCategory.Profanity, ReferenceUtc);

            Assert.That(state.ChatAccountBanEndsAtUtc, Is.Null);
        }

        private static ChatAccountInfractionState CreateExpiredTemporaryBanState()
        {
            return new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = ChatInfractionRules.ChatInfractionPointThreshold,
                ThreateningChatMessageCount = SingleIncrement,
                PreviousTemporaryChatBanCount = SingleIncrement,
                IsChatAccountPermanentlyBanned = false,
                ChatAccountBanEndsAtUtc = ReferenceUtc.AddHours(-OneHourOffset)
            };
        }
    }
}
