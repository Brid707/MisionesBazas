using System;
using Model.Services;
using NUnit.Framework;
using PlayerRadioCommunicationSnapshotContract = Model.GameServices.PlayerRadioCommunicationSnapshot;
using RadioAvailabilitySnapshotContract = Model.GameServices.RadioAvailabilitySnapshot;
using RadioCommunicationConfirmationContract = Model.GameServices.RadioCommunicationConfirmation;
using RadioCommunicationFailureReasonContract = Model.GameServices.RadioCommunicationFailureReason;
using RadioCommunicationMarkerContract = Model.GameServices.RadioCommunicationMarker;
using RadioCommunicationSubmissionContract = Model.GameServices.RadioCommunicationSubmission;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsRadioCommunicationContractMapper
    {
        private const int UnknownValue = int.MaxValue;
        private const string LobbyCode = "ABC123";
        private const int MissionAttemptId = 104;
        private const long ExpectedMatchStateVersion = 105;
        private const int CardId = 106;
        private const int ParticipantUserId = 107;
        private const int CommunicatedCardId = 108;

        private static readonly Guid RadioCommunicationSubmissionId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000001");
        private static readonly Guid MatchId = new Guid("5f1c4f0e-6f0b-4a53-9f0e-000000000003");

        [Test]
        public void MapAvailability_MissingAvailability_ReturnsNull()
        {
            RadioAvailabilitySnapshot availability = RadioCommunicationContractMapper.MapAvailability(null);

            Assert.That(availability, Is.Null);
        }

        [Test]
        public void MapAvailability_AvailableRadio_PreservesData()
        {
            var contract = new RadioAvailabilitySnapshotContract
            {
                IsAvailable = true,
                FailureReason = RadioCommunicationFailureReasonContract.InvalidSubmission
            };

            RadioAvailabilitySnapshot availability = RadioCommunicationContractMapper.MapAvailability(contract);

            Assert.That(new object[] { availability.IsAvailable, availability.FailureReason },
                Is.EqualTo(new object[] { true, RadioCommunicationFailureReason.InvalidSubmission }));
        }

        [Test]
        public void MapConfirmation_MissingConfirmation_ReturnsNull()
        {
            RadioCommunicationConfirmation confirmation = RadioCommunicationContractMapper.MapConfirmation(null);

            Assert.That(confirmation, Is.Null);
        }

        [Test]
        public void MapConfirmation_PublishedCard_PreservesSubmission()
        {
            var contract = new RadioCommunicationConfirmationContract
            {
                RadioCommunicationSubmissionId = RadioCommunicationSubmissionId
            };

            RadioCommunicationConfirmation confirmation = RadioCommunicationContractMapper.MapConfirmation(contract);

            Assert.That(confirmation.RadioCommunicationSubmissionId, Is.EqualTo(RadioCommunicationSubmissionId));
        }

        [Test]
        public void MapToContract_SelectedCard_PreservesData()
        {
            var submission = new RadioCommunicationSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = MatchId,
                MissionAttemptId = MissionAttemptId,
                RadioCommunicationSubmissionId = RadioCommunicationSubmissionId,
                ExpectedMatchStateVersion = ExpectedMatchStateVersion,
                CardId = CardId,
                SelectedMarker = RadioCommunicationMarker.Highest
            };

            RadioCommunicationSubmissionContract contract = RadioCommunicationContractMapper.MapToContract(submission);

            Assert.That(new object[] { contract.LobbyCode, contract.MatchId, contract.MissionAttemptId,
                contract.RadioCommunicationSubmissionId, contract.ExpectedMatchStateVersion, contract.CardId,
                contract.SelectedMarker }, Is.EqualTo(new object[] { LobbyCode, MatchId, MissionAttemptId,
                RadioCommunicationSubmissionId, ExpectedMatchStateVersion, CardId,
                RadioCommunicationMarkerContract.Highest }));
        }

        [Test]
        public void MapCommunications_MissingList_ReturnsNull()
        {
            PlayerRadioCommunicationSnapshot[] communications =
                RadioCommunicationContractMapper.MapCommunications(null);

            Assert.That(communications, Is.Null);
        }

        [Test]
        public void MapCommunications_ListWithMissingEntry_KeepsOnlyCommunications()
        {
            var communication = new PlayerRadioCommunicationSnapshotContract
            {
                ParticipantUserId = ParticipantUserId,
                CommunicatedCardId = CommunicatedCardId,
                Marker = RadioCommunicationMarkerContract.Lowest,
                HasCommunicatedCardBeenPlayed = true
            };

            PlayerRadioCommunicationSnapshot[] communications =
                RadioCommunicationContractMapper.MapCommunications(new[] { null, communication });

            Assert.That(communications, Has.One.Matches<PlayerRadioCommunicationSnapshot>(IsExpectedCommunication));
        }

        [Test]
        public void MapAvailability_UnknownReason_ReportsUnavailableOperation()
        {
            var contract = new RadioAvailabilitySnapshotContract
            {
                FailureReason = (RadioCommunicationFailureReasonContract)UnknownValue
            };

            RadioAvailabilitySnapshot availability = RadioCommunicationContractMapper.MapAvailability(contract);

            Assert.That(availability.FailureReason, Is.EqualTo(RadioCommunicationFailureReason.OperationUnavailable));
        }

        [Test]
        public void MapToContract_UnknownMarker_SendsNoMarker()
        {
            var submission = new RadioCommunicationSubmission
            {
                SelectedMarker = (RadioCommunicationMarker)UnknownValue
            };

            RadioCommunicationSubmissionContract contract = RadioCommunicationContractMapper.MapToContract(submission);

            Assert.That(contract.SelectedMarker, Is.EqualTo(RadioCommunicationMarkerContract.None));
        }

        [Test]
        public void MapCommunications_UnknownMarker_HidesMarker()
        {
            var communication = new PlayerRadioCommunicationSnapshotContract
            {
                Marker = (RadioCommunicationMarkerContract)UnknownValue
            };

            PlayerRadioCommunicationSnapshot[] communications =
                RadioCommunicationContractMapper.MapCommunications(new[] { communication });

            Assert.That(communications[0].Marker, Is.EqualTo(RadioCommunicationMarker.Hidden));
        }

        private static bool IsExpectedCommunication(PlayerRadioCommunicationSnapshot communication)
        {
            return communication.ParticipantUserId == ParticipantUserId &&
                communication.CommunicatedCardId == CommunicatedCardId &&
                communication.Marker == RadioCommunicationMarker.Lowest && communication.HasCommunicatedCardBeenPlayed;
        }
    }
}
