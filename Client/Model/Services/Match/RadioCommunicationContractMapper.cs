using System.Collections.Generic;
using System.Linq;
using PlayerRadioCommunicationSnapshotContract = Model.GameServices.PlayerRadioCommunicationSnapshot;
using RadioAvailabilitySnapshotContract = Model.GameServices.RadioAvailabilitySnapshot;
using RadioCommunicationConfirmationContract = Model.GameServices.RadioCommunicationConfirmation;
using RadioCommunicationMarkerContract = Model.GameServices.RadioCommunicationMarker;
using RadioCommunicationSubmissionContract = Model.GameServices.RadioCommunicationSubmission;

namespace Model.Services
{
    /// <summary>Translates the radio communication contracts to client models and back.</summary>
    internal static class RadioCommunicationContractMapper
    {
        public static PlayerRadioCommunicationSnapshot[] MapCommunications(
            IEnumerable<PlayerRadioCommunicationSnapshotContract> communications)
        {
            return communications?.Where(communication => communication != null).Select(MapCommunication).ToArray();
        }

        public static RadioAvailabilitySnapshot MapAvailability(RadioAvailabilitySnapshotContract availability)
        {
            RadioAvailabilitySnapshot mappedAvailability = null;
            if (availability != null)
            {
                mappedAvailability = new RadioAvailabilitySnapshot
                {
                    IsAvailable = availability.IsAvailable,
                    FailureReason = ContractEnumMapper.Map(availability.FailureReason,
                        RadioCommunicationFailureReason.OperationUnavailable)
                };
            }
            return mappedAvailability;
        }

        public static RadioCommunicationConfirmation MapConfirmation(
            RadioCommunicationConfirmationContract confirmation)
        {
            RadioCommunicationConfirmation mappedConfirmation = null;
            if (confirmation != null)
            {
                mappedConfirmation = new RadioCommunicationConfirmation
                {
                    RadioCommunicationSubmissionId = confirmation.RadioCommunicationSubmissionId
                };
            }
            return mappedConfirmation;
        }

        public static RadioCommunicationSubmissionContract MapToContract(RadioCommunicationSubmission submission)
        {
            return new RadioCommunicationSubmissionContract
            {
                LobbyCode = submission.LobbyCode,
                MatchId = submission.MatchId,
                MissionAttemptId = submission.MissionAttemptId,
                RadioCommunicationSubmissionId = submission.RadioCommunicationSubmissionId,
                ExpectedMatchStateVersion = submission.ExpectedMatchStateVersion,
                CardId = submission.CardId,
                SelectedMarker = ContractEnumMapper.Map(submission.SelectedMarker,
                    RadioCommunicationMarkerContract.None)
            };
        }

        private static PlayerRadioCommunicationSnapshot MapCommunication(
            PlayerRadioCommunicationSnapshotContract communication)
        {
            return new PlayerRadioCommunicationSnapshot
            {
                ParticipantUserId = communication.ParticipantUserId,
                CommunicatedCardId = communication.CommunicatedCardId,
                Marker = ContractEnumMapper.Map(communication.Marker, RadioCommunicationMarker.Hidden),
                HasCommunicatedCardBeenPlayed = communication.HasCommunicatedCardBeenPlayed
            };
        }
    }
}
