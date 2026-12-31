using System;
using Model.Services;
using NUnit.Framework;
using ChatAccountBanNoticeContract = Model.GameServices.ChatAccountBanNotice;
using ChatAccountBanTypeContract = Model.GameServices.ChatAccountBanType;
using ChatInfractionNoticeContract = Model.GameServices.ChatInfractionNotice;
using ChatMessageRejectionReasonContract = Model.GameServices.ChatMessageRejectionReason;
using LobbyChatMessageSubmissionContract = Model.GameServices.LobbyChatMessageSubmission;
using LobbyChatMessageSubmissionOutcomeContract = Model.GameServices.LobbyChatMessageSubmissionOutcome;
using LobbyMessageContract = Model.GameServices.LobbyMessage;

namespace Client.Model.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyChatContractMapper
    {
        private const int SenderUserId = 7;
        private const int CurrentInfractionPoints = 2;
        private const int AccumulatedInfractionPoints = 6;
        private const int InfractionPointThreshold = 10;
        private const int RemainingInfractionPoints = 4;
        private const string SenderUsername = "captain_one";
        private const string LobbyCode = "ABC123";
        private const string MessageText = "Ready for launch";
        private const ChatMessageRejectionReasonContract UnknownRejectionReason =
            (ChatMessageRejectionReasonContract)int.MaxValue;
        private const ChatAccountBanTypeContract UnknownAccountBanType = (ChatAccountBanTypeContract)int.MaxValue;

        private static readonly DateTime EvaluatedAtUtc = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime BanEndsAtUtc = new DateTime(2026, 1, 16, 0, 0, 0, DateTimeKind.Utc);
        private static readonly Guid SubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-0a6f1f6f2b11");

        [Test]
        public void MapMessage_MissingMessage_ReturnsNull()
        {
            LobbyMessage message = LobbyChatContractMapper.MapMessage(null);

            Assert.That(message, Is.Null);
        }

        [Test]
        public void MapMessage_PublishedMessage_PreservesData()
        {
            var contract = new LobbyMessageContract
            {
                SenderUserId = SenderUserId,
                SenderUsername = SenderUsername,
                Message = MessageText
            };

            LobbyMessage message = LobbyChatContractMapper.MapMessage(contract);

            Assert.That(new object[] { message.SenderUserId, message.SenderUsername, message.Message },
                Is.EqualTo(new object[] { SenderUserId, SenderUsername, MessageText }));
        }

        [Test]
        public void MapToContract_PendingSubmission_PreservesData()
        {
            var submission = new LobbyChatMessageSubmission
            {
                ChatMessageSubmissionId = SubmissionId,
                LobbyCode = LobbyCode,
                OriginalChatMessageText = MessageText
            };

            LobbyChatMessageSubmissionContract contract = LobbyChatContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.ChatMessageSubmissionId, contract.LobbyCode,
                contract.OriginalChatMessageText }, Is.EqualTo(new object[] { SubmissionId, LobbyCode, MessageText }));
        }

        [Test]
        public void MapSubmissionOutcome_UnavailableService_ReturnsNull()
        {
            LobbyChatMessageSubmissionOutcome outcome = LobbyChatContractMapper.MapSubmissionOutcome(null);

            Assert.That(outcome, Is.Null);
        }

        [Test]
        public void MapSubmissionOutcome_AcceptedMessage_OmitsNotices()
        {
            var contract = new LobbyChatMessageSubmissionOutcomeContract { IsChatMessageAccepted = true };

            LobbyChatMessageSubmissionOutcome outcome = LobbyChatContractMapper.MapSubmissionOutcome(contract);

            Assert.That(new object[] { outcome.IsChatMessageAccepted, outcome.ChatInfractionNotice,
                outcome.ChatAccountBanNotice }, Is.EqualTo(new object[] { true, null, null }));
        }

        [Test]
        public void MapSubmissionOutcome_BannedAccount_IncludesBanNotice()
        {
            var contract = new LobbyChatMessageSubmissionOutcomeContract
            {
                ChatAccountBanNotice = new ChatAccountBanNoticeContract { EvaluatedAtUtc = EvaluatedAtUtc }
            };

            LobbyChatMessageSubmissionOutcome outcome = LobbyChatContractMapper.MapSubmissionOutcome(contract);

            Assert.That(outcome.ChatAccountBanNotice.EvaluatedAtUtc, Is.EqualTo(EvaluatedAtUtc));
        }

        [Test]
        public void MapSubmissionOutcome_InfractionDetected_PreservesPoints()
        {
            var contract = new LobbyChatMessageSubmissionOutcomeContract
            {
                ChatInfractionNotice = new ChatInfractionNoticeContract
                {
                    CurrentMessageInfractionPoints = CurrentInfractionPoints,
                    AccumulatedChatInfractionPoints = AccumulatedInfractionPoints,
                    ChatInfractionPointThreshold = InfractionPointThreshold,
                    RemainingChatInfractionPointsBeforeBan = RemainingInfractionPoints
                }
            };

            ChatInfractionNotice notice = LobbyChatContractMapper.MapSubmissionOutcome(contract).ChatInfractionNotice;

            Assert.That(new[] { notice.CurrentMessageInfractionPoints, notice.AccumulatedChatInfractionPoints,
                notice.ChatInfractionPointThreshold, notice.RemainingChatInfractionPointsBeforeBan },
                Is.EqualTo(new[] { CurrentInfractionPoints, AccumulatedInfractionPoints, InfractionPointThreshold,
                RemainingInfractionPoints }));
        }

        [Test]
        public void MapSubmissionOutcome_EveryContractReason_PreservesReasonName(
            [Values] ChatMessageRejectionReasonContract rejectionReason)
        {
            var contract = new LobbyChatMessageSubmissionOutcomeContract
            {
                ChatMessageRejectionReason = rejectionReason
            };

            LobbyChatMessageSubmissionOutcome outcome = LobbyChatContractMapper.MapSubmissionOutcome(contract);

            Assert.That(outcome.ChatMessageRejectionReason.ToString(), Is.EqualTo(rejectionReason.ToString()));
        }

        [Test]
        public void MapSubmissionOutcome_UnknownContractReason_ReportsUnknownDelivery()
        {
            var contract = new LobbyChatMessageSubmissionOutcomeContract
            {
                ChatMessageRejectionReason = UnknownRejectionReason
            };

            LobbyChatMessageSubmissionOutcome outcome = LobbyChatContractMapper.MapSubmissionOutcome(contract);

            Assert.That(outcome.ChatMessageRejectionReason, Is.EqualTo(ChatMessageRejectionReason.ChatDeliveryUnknown));
        }

        [Test]
        public void MapAccountBanNotice_MissingNotice_ReturnsNull()
        {
            ChatAccountBanNotice notice = LobbyChatContractMapper.MapAccountBanNotice(null);

            Assert.That(notice, Is.Null);
        }

        [Test]
        public void MapAccountBanNotice_TemporaryBan_PreservesDates()
        {
            var contract = new ChatAccountBanNoticeContract
            {
                ChatAccountBanEndsAtUtc = BanEndsAtUtc,
                EvaluatedAtUtc = EvaluatedAtUtc
            };

            ChatAccountBanNotice notice = LobbyChatContractMapper.MapAccountBanNotice(contract);

            Assert.That(new object[] { notice.ChatAccountBanEndsAtUtc, notice.EvaluatedAtUtc },
                Is.EqualTo(new object[] { BanEndsAtUtc, EvaluatedAtUtc }));
        }

        [Test]
        public void MapAccountBanNotice_EveryContractType_PreservesTypeName(
            [Values] ChatAccountBanTypeContract accountBanType)
        {
            var contract = new ChatAccountBanNoticeContract { ChatAccountBanType = accountBanType };

            ChatAccountBanNotice notice = LobbyChatContractMapper.MapAccountBanNotice(contract);

            Assert.That(notice.ChatAccountBanType.ToString(), Is.EqualTo(accountBanType.ToString()));
        }

        [Test]
        public void MapAccountBanNotice_UnknownContractType_ReportsUnspecifiedType()
        {
            var contract = new ChatAccountBanNoticeContract { ChatAccountBanType = UnknownAccountBanType };

            ChatAccountBanNotice notice = LobbyChatContractMapper.MapAccountBanNotice(contract);

            Assert.That(notice.ChatAccountBanType, Is.EqualTo(ChatAccountBanType.Unspecified));
        }
    }
}
