using System;
using System.IO;
using System.Runtime.Serialization;
using NUnit.Framework;
using Services.DataContracts;

namespace Server.Services.Tests.Contracts
{
    [TestFixture]
    public sealed class TestsLobbyChatMessageSubmissionOutcome
    {
        private static readonly Guid SubmissionId = Guid.Parse("7f4bde51-1c1e-4d64-9d0f-9f6cc3a4a001");

        [Test]
        public void CreateEvaluated_NoRejectionReason_IsAccepted()
        {
            LobbyChatMessageSubmissionOutcome outcome = CreateEvaluatedOutcome(LobbyChatMessageRejectionReason.None);

            Assert.That(outcome.IsChatMessageAccepted, Is.True);
        }

        [Test]
        public void CreateRejected_NoRejectionReason_ThrowsInvalidOperationException()
        {
            Assert.That(() => LobbyChatMessageSubmissionOutcome.CreateRejected(SubmissionId,
                LobbyChatMessageRejectionReason.None), Throws.InvalidOperationException);
        }

        [Test]
        public void CreateEvaluated_MissingInfractionNotice_ThrowsArgumentNullException()
        {
            Assert.That(() => LobbyChatMessageSubmissionOutcome.CreateEvaluated(LobbyChatMessageRejectionReason.None,
                null, false), Throws.ArgumentNullException);
        }

        [Test]
        public void AttachAccountBan_AcceptedSubmission_ThrowsInvalidOperationException()
        {
            LobbyChatMessageSubmissionOutcome outcome = CreateEvaluatedOutcome(LobbyChatMessageRejectionReason.None);

            Assert.That(() => outcome.AttachAccountBan(new ChatAccountBanNotice()), Throws.InvalidOperationException);
        }

        [Test]
        public void DataContractSerializer_BannedOutcome_PreservesBanNotice()
        {
            LobbyChatMessageSubmissionOutcome outcome = CreateEvaluatedOutcome(
                LobbyChatMessageRejectionReason.ChatAccountBanned);
            outcome.AttachAccountBan(new ChatAccountBanNotice { ChatMessageSubmissionId = SubmissionId });

            LobbyChatMessageSubmissionOutcome restoredOutcome = SerializeAndRestore(outcome);

            Assert.That(restoredOutcome.ChatAccountBanNotice.ChatMessageSubmissionId, Is.EqualTo(SubmissionId));
        }

        private static LobbyChatMessageSubmissionOutcome CreateEvaluatedOutcome(
            LobbyChatMessageRejectionReason rejectionReason)
        {
            return LobbyChatMessageSubmissionOutcome.CreateEvaluated(rejectionReason,
                new ChatInfractionNotice { ChatMessageSubmissionId = SubmissionId }, false);
        }

        private static LobbyChatMessageSubmissionOutcome SerializeAndRestore(LobbyChatMessageSubmissionOutcome outcome)
        {
            var serializer = new DataContractSerializer(typeof(LobbyChatMessageSubmissionOutcome));
            using (var stream = new MemoryStream())
            {
                serializer.WriteObject(stream, outcome);
                stream.Position = 0;
                return (LobbyChatMessageSubmissionOutcome)serializer.ReadObject(stream);
            }
        }
    }
}
