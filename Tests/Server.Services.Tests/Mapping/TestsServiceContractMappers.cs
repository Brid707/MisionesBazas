using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Application.Models;
using Domain;
using NUnit.Framework;
using TrickTakingMissions.Rules.Enums;
using Contract = Services.DataContracts;

namespace Server.Services.Tests.Mapping
{
    [TestFixture]
    public sealed class TestsServiceContractMappers
    {
        private const string ServicesAssemblyName = "Services";
        private const string DepartureMapperTypeName = "Services.Mapping.DepartureResolutionMapper";
        private const string DistressMapperTypeName = "Services.Mapping.DistressSignalMapper";
        private const string ChatRejectionMapperTypeName = "Services.Mapping.LobbyChatMessageRejectionMapper";
        private const string ObjectiveDraftMapperTypeName = "Services.Mapping.MissionObjectiveDraftMapper";
        private const string PreparationMapperTypeName = "Services.Mapping.MissionPreparationMapper";
        private const string RetryMapperTypeName = "Services.Mapping.MissionRetryMapper";
        private const string RadioMapperTypeName = "Services.Mapping.RadioCommunicationMapper";

        private const string MapSubmissionMethodName = "MapSubmission";
        private const string MapResolutionStatusMethodName = "MapResolutionStatus";
        private const string MapRejectionMethodName = "MapRejection";
        private const string MapRejectionReasonMethodName = "MapRejectionReason";
        private const string MapSnapshotMethodName = "MapSnapshot";
        private const string MapReconnectionSnapshotMethodName = "MapReconnectionSnapshot";
        private const string MapDecisionMethodName = "MapDecision";
        private const string MapRequestMethodName = "MapRequest";

        private const string LobbyCode = "MAP11";
        private const int AttemptId = 3;
        private const int CardId = 15;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int RemainingParticipantsCount = 3;
        private const int RestartVotesCount = 2;
        private const int ReturnVotesCount = 1;
        private const int RemainingGraceSeconds = 45;
        private const int UndefinedEnumValue = 999;
        private const long ExpectedVersion = 8L;

        [TestCaseSource(nameof(DepartureVoteOptionValues))]
        public void MapSubmission_DeclaredDepartureVoteOption_PreservesSemanticName(
            Contract.MatchDepartureVoteOption option)
        {
            Contract.DepartureResolutionVoteSubmission submission = new Contract.DepartureResolutionVoteSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = AttemptId,
                ExpectedMatchStateVersion = ExpectedVersion,
                SelectedOption = option
            };

            DepartureResolutionRequest mapped = (DepartureResolutionRequest)InvokeStaticMapper(DepartureMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.SelectedOption.ToString(), Is.EqualTo(option.ToString()));
        }

        [Test]
        public void MapSubmission_UndefinedDepartureVoteOption_ThrowsArgumentOutOfRangeException()
        {
            Contract.DepartureResolutionVoteSubmission submission = new Contract.DepartureResolutionVoteSubmission
            {
                LobbyCode = LobbyCode,
                SelectedOption = (Contract.MatchDepartureVoteOption)UndefinedEnumValue
            };

            TestDelegate mapSubmission = () =>
                InvokeStaticMapper(DepartureMapperTypeName, MapSubmissionMethodName, submission);

            Assert.That(mapSubmission,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(DepartureResolutionStatusValues))]
        public void MapResolutionStatus_DeclaredStatus_PreservesSemanticName(MatchDepartureResolutionStatus status)
        {
            string expectedName = status.ToString();

            Contract.MatchDepartureOutcomeStatus mapped =
                (Contract.MatchDepartureOutcomeStatus)InvokeStaticMapper(DepartureMapperTypeName,
                    MapResolutionStatusMethodName, status);

            Assert.That(mapped.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapResolutionStatus_UndefinedStatus_ThrowsArgumentOutOfRangeException()
        {
            MatchDepartureResolutionStatus undefinedStatus = (MatchDepartureResolutionStatus)UndefinedEnumValue;

            TestDelegate mapStatus = () =>
                InvokeStaticMapper(DepartureMapperTypeName, MapResolutionStatusMethodName, undefinedStatus);

            Assert.That(mapStatus,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(DepartureRejectionValues))]
        public void MapRejection_DeclaredDepartureRejection_PreservesSemanticName(
            DepartureResolutionRejection rejection)
        {
            string expectedName = rejection.ToString();

            Contract.DepartureResolutionFailureReason mapped =
                (Contract.DepartureResolutionFailureReason)InvokeStaticMapper(DepartureMapperTypeName,
                    MapRejectionMethodName, rejection);

            Assert.That(mapped.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapRejection_UndefinedDepartureRejection_FallsBackToInvalidSubmission()
        {
            DepartureResolutionRejection undefinedRejection = (DepartureResolutionRejection)UndefinedEnumValue;

            Contract.DepartureResolutionFailureReason mapped =
                (Contract.DepartureResolutionFailureReason)InvokeStaticMapper(DepartureMapperTypeName,
                    MapRejectionMethodName, undefinedRejection);

            Assert.That(mapped, Is.EqualTo(Contract.DepartureResolutionFailureReason.InvalidSubmission));
        }

        [Test]
        public void MapSnapshot_NullDepartureSnapshot_ReturnsNull()
        {
            MatchDepartureResolutionSnapshot nullSnapshot = null;

            Contract.MatchDepartureResolutionSnapshot mapped =
                (Contract.MatchDepartureResolutionSnapshot)InvokeStaticMapperWithTypes(DepartureMapperTypeName,
                    MapSnapshotMethodName,
                    new[] { typeof(MatchDepartureResolutionSnapshot) }, new object[] { nullSnapshot });

            Assert.That(mapped, Is.Null);
        }

        [Test]
        public void MapSnapshot_PopulatedDepartureSnapshot_CopiesAllFields()
        {
            MatchDepartureResolutionSnapshot snapshot = new MatchDepartureResolutionSnapshot
            {
                IsVotingActive = true,
                DepartedUserId = FirstUserId,
                RemainingParticipantsCount = RemainingParticipantsCount,
                VotedUserIds = new[] { SecondUserId },
                RestartVotesCount = RestartVotesCount,
                ReturnToLobbyVotesCount = ReturnVotesCount
            };

            Contract.MatchDepartureResolutionSnapshot mapped =
                (Contract.MatchDepartureResolutionSnapshot)InvokeStaticMapper(DepartureMapperTypeName,
                    MapSnapshotMethodName, snapshot);

            Assert.That(mapped.IsVotingActive && mapped.DepartedUserId == FirstUserId &&
                mapped.RemainingParticipantsCount == RemainingParticipantsCount &&
                mapped.RestartVotesCount == RestartVotesCount &&
                mapped.ReturnToLobbyVotesCount == ReturnVotesCount &&
                mapped.VotedUserIds.SequenceEqual(new[] { SecondUserId }), Is.True);
        }

        [Test]
        public void MapReconnectionSnapshot_NullSnapshot_ReturnsNull()
        {
            MatchReconnectionSnapshot nullSnapshot = null;

            Contract.MatchReconnectionSnapshot mapped =
                (Contract.MatchReconnectionSnapshot)InvokeStaticMapperWithTypes(DepartureMapperTypeName,
                    MapReconnectionSnapshotMethodName,
                    new[] { typeof(MatchReconnectionSnapshot) }, new object[] { nullSnapshot });

            Assert.That(mapped, Is.Null);
        }

        [Test]
        public void MapReconnectionSnapshot_PopulatedSnapshot_CopiesAllFields()
        {
            MatchReconnectionSnapshot snapshot = new MatchReconnectionSnapshot
            {
                IsWaitingForReconnection = true,
                DisconnectedUserIds = new[] { FirstUserId },
                RemainingGraceSeconds = RemainingGraceSeconds
            };

            Contract.MatchReconnectionSnapshot mapped =
                (Contract.MatchReconnectionSnapshot)InvokeStaticMapper(DepartureMapperTypeName,
                    MapReconnectionSnapshotMethodName, snapshot);

            Assert.That(mapped.IsWaitingForReconnection &&
                mapped.RemainingGraceSeconds == RemainingGraceSeconds &&
                mapped.DisconnectedUserIds.SequenceEqual(new[] { FirstUserId }), Is.True);
        }

        [TestCaseSource(nameof(DistressActionValues))]
        public void MapSubmission_DeclaredDistressAction_PreservesSemanticName(
            Contract.DistressSignalActionType actionType)
        {
            Contract.DistressSignalSubmission submission = new Contract.DistressSignalSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = AttemptId,
                CardIdToPass = CardId,
                SelectedDirection = Contract.DistressPassDirection.Left,
                IsVoteAccepted = true,
                ActionType = actionType
            };

            DistressSignalRequest mapped = (DistressSignalRequest)InvokeStaticMapper(DistressMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.ActionType.ToString() == actionType.ToString() &&
                mapped.SelectedDirection == PassDirection.Left, Is.True);
        }

        [Test]
        public void MapSubmission_UndefinedDistressAction_ThrowsArgumentOutOfRangeException()
        {
            Contract.DistressSignalSubmission submission = new Contract.DistressSignalSubmission
            {
                LobbyCode = LobbyCode,
                ActionType = (Contract.DistressSignalActionType)UndefinedEnumValue
            };

            TestDelegate mapSubmission = () =>
                InvokeStaticMapper(DistressMapperTypeName, MapSubmissionMethodName, submission);

            Assert.That(mapSubmission,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(DistressRejectionValues))]
        public void MapRejection_DeclaredDistressRejection_PreservesSemanticName(DistressSignalRejection rejection)
        {
            string expectedName = rejection.ToString();

            Contract.DistressSignalFailureReason mapped =
                (Contract.DistressSignalFailureReason)InvokeStaticMapper(DistressMapperTypeName,
                    MapRejectionMethodName, rejection);

            Assert.That(mapped.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapRejection_UndefinedDistressRejection_FallsBackToInvalidSubmission()
        {
            DistressSignalRejection undefinedRejection = (DistressSignalRejection)UndefinedEnumValue;

            Contract.DistressSignalFailureReason mapped =
                (Contract.DistressSignalFailureReason)InvokeStaticMapper(DistressMapperTypeName,
                    MapRejectionMethodName, undefinedRejection);

            Assert.That(mapped, Is.EqualTo(Contract.DistressSignalFailureReason.InvalidSubmission));
        }

        [TestCaseSource(nameof(ChatRejectionReasonValues))]
        public void MapRejectionReason_DeclaredChatRejection_PreservesSemanticName(ChatMessageRejectionReason reason)
        {
            string expectedName = reason.ToString();

            Contract.LobbyChatMessageRejectionReason mapped =
                (Contract.LobbyChatMessageRejectionReason)InvokeStaticMapper(ChatRejectionMapperTypeName,
                    MapRejectionReasonMethodName, reason);

            Assert.That(mapped.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapRejectionReason_UndefinedChatRejection_FallsBackToChatDeliveryUnknown()
        {
            ChatMessageRejectionReason undefinedReason = (ChatMessageRejectionReason)UndefinedEnumValue;

            Contract.LobbyChatMessageRejectionReason mapped =
                (Contract.LobbyChatMessageRejectionReason)InvokeStaticMapper(ChatRejectionMapperTypeName,
                    MapRejectionReasonMethodName, undefinedReason);

            Assert.That(mapped, Is.EqualTo(Contract.LobbyChatMessageRejectionReason.ChatDeliveryUnknown));
        }

        [Test]
        public void MapSubmission_SelectObjectiveDraftAction_CopiesAllFields()
        {
            Guid submissionId = Guid.NewGuid();
            Guid objectiveId = Guid.NewGuid();
            Contract.MissionObjectiveDraftSubmission submission = new Contract.MissionObjectiveDraftSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = AttemptId,
                ObjectiveDraftSubmissionId = submissionId,
                ExpectedMatchStateVersion = ExpectedVersion,
                ObjectiveDraftAction = Contract.MissionObjectiveDraftAction.SelectObjective,
                SelectedMissionObjectiveId = objectiveId
            };

            ObjectiveDraftSubmission mapped = (ObjectiveDraftSubmission)InvokeStaticMapper(ObjectiveDraftMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.ObjectiveDraftAction == ObjectiveDraftAction.SelectObjective &&
                mapped.ObjectiveDraftSubmissionId == submissionId &&
                mapped.SelectedMissionObjectiveId == objectiveId, Is.True);
        }

        [Test]
        public void MapSubmission_UndefinedDraftAction_MapsToUnspecified()
        {
            Contract.MissionObjectiveDraftSubmission submission = new Contract.MissionObjectiveDraftSubmission
            {
                LobbyCode = LobbyCode,
                ObjectiveDraftAction = (Contract.MissionObjectiveDraftAction)UndefinedEnumValue
            };

            ObjectiveDraftSubmission mapped = (ObjectiveDraftSubmission)InvokeStaticMapper(ObjectiveDraftMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.ObjectiveDraftAction, Is.EqualTo(ObjectiveDraftAction.Unspecified));
        }

        [TestCaseSource(nameof(ObjectiveDraftRejectionValues))]
        public void MapDecision_DeclaredObjectiveDraftRejection_PreservesSemanticName(
            ObjectiveDraftRejectionReason rejectionReason)
        {
            ObjectiveDraftDecision decision = new ObjectiveDraftDecision
            {
                ObjectiveDraftSubmissionId = Guid.NewGuid(),
                IsAccepted = rejectionReason == ObjectiveDraftRejectionReason.None,
                RejectionReason = rejectionReason,
                CommittedMatchStateVersion = ExpectedVersion,
                HasCompletedSelectionFreeCycle = true
            };

            Contract.MissionObjectiveDraftDecision mapped =
                (Contract.MissionObjectiveDraftDecision)InvokeStaticMapper(ObjectiveDraftMapperTypeName,
                    MapDecisionMethodName, decision);

            Assert.That(mapped.RejectionReason.ToString(), Is.EqualTo(rejectionReason.ToString()));
        }

        [Test]
        public void MapDecision_UndefinedObjectiveDraftRejection_MarksRejectedWithInvalidSubmission()
        {
            ObjectiveDraftDecision decision = new ObjectiveDraftDecision
            {
                IsAccepted = true,
                RejectionReason = (ObjectiveDraftRejectionReason)UndefinedEnumValue,
                HasCompletedSelectionFreeCycle = true
            };

            Contract.MissionObjectiveDraftDecision mapped =
                (Contract.MissionObjectiveDraftDecision)InvokeStaticMapper(ObjectiveDraftMapperTypeName,
                    MapDecisionMethodName, decision);

            Assert.That(!mapped.IsAccepted && !mapped.HasCompletedSelectionFreeCycle &&
                mapped.RejectionReason == Contract.MissionObjectiveDraftRejectionReason.InvalidSubmission, Is.True);
        }

        [Test]
        public void MapSubmission_HeartNineIdentificationSubmission_SetsIdentifyHeartNineAction()
        {
            Contract.HeartNineIdentificationSubmission submission = new Contract.HeartNineIdentificationSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = AttemptId,
                MissionPreparationStageId = Guid.NewGuid(),
                MissionPreparationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = ExpectedVersion
            };

            MissionPreparationRequest mapped = (MissionPreparationRequest)InvokeStaticMapper(PreparationMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.Action == MissionPreparationAction.IdentifyHeartNineOwner &&
                mapped.LobbyCode == LobbyCode, Is.True);
        }

        [Test]
        public void MapSubmission_TrickDistributionSubmission_CopiesAssignedWinnerUserIds()
        {
            Contract.MissionTrickDistributionSubmission submission = new Contract.MissionTrickDistributionSubmission
            {
                LobbyCode = LobbyCode,
                FirstFourTricksWinnerParticipantUserId = FirstUserId,
                LastTrickWinnerParticipantUserId = SecondUserId
            };

            MissionPreparationRequest mapped = (MissionPreparationRequest)InvokeStaticMapper(PreparationMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.Action == MissionPreparationAction.AssignTrickDistribution &&
                mapped.FirstFourTricksWinnerParticipantUserId == FirstUserId &&
                mapped.LastTrickWinnerParticipantUserId == SecondUserId, Is.True);
        }

        [Test]
        public void MapSubmission_RoleAssignmentSubmission_CopiesSelectedParticipantUserId()
        {
            Contract.MissionRoleAssignmentSubmission submission = new Contract.MissionRoleAssignmentSubmission
            {
                LobbyCode = LobbyCode,
                SelectedParticipantUserId = SecondUserId
            };

            MissionPreparationRequest mapped = (MissionPreparationRequest)InvokeStaticMapper(PreparationMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.Action == MissionPreparationAction.AssignRole &&
                mapped.SelectedParticipantUserId == SecondUserId, Is.True);
        }

        [Test]
        public void MapSubmission_BlindObjectiveYesResponse_MapsToDomainYes()
        {
            Contract.BlindObjectiveResponseSubmission submission = new Contract.BlindObjectiveResponseSubmission
            {
                LobbyCode = LobbyCode,
                Response = Contract.BlindObjectiveResponse.Yes
            };

            MissionPreparationRequest mapped = (MissionPreparationRequest)InvokeStaticMapper(PreparationMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.Action == MissionPreparationAction.RecordBlindResponse &&
                mapped.Response == BlindObjectiveCapableResponse.Yes, Is.True);
        }

        [Test]
        public void MapSubmission_BlindObjectiveNoResponse_MapsToDomainNo()
        {
            Contract.BlindObjectiveResponseSubmission submission = new Contract.BlindObjectiveResponseSubmission
            {
                LobbyCode = LobbyCode,
                Response = Contract.BlindObjectiveResponse.No
            };

            MissionPreparationRequest mapped = (MissionPreparationRequest)InvokeStaticMapper(PreparationMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.Response, Is.EqualTo(BlindObjectiveCapableResponse.No));
        }

        [TestCaseSource(nameof(MissionPreparationRejectionValues))]
        public void MapRejection_DeclaredMissionPreparationRejection_PreservesSemanticName(
            MissionPreparationRejection rejection)
        {
            string expectedName = rejection.ToString();

            Contract.MissionPreparationFailureReason mapped =
                (Contract.MissionPreparationFailureReason)InvokeStaticMapper(PreparationMapperTypeName,
                    MapRejectionMethodName, rejection);

            Assert.That(mapped.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapRejection_UndefinedMissionPreparationRejection_ThrowsArgumentOutOfRangeException()
        {
            MissionPreparationRejection undefinedRejection = (MissionPreparationRejection)UndefinedEnumValue;

            TestDelegate mapRejection = () =>
                InvokeStaticMapper(PreparationMapperTypeName, MapRejectionMethodName, undefinedRejection);

            Assert.That(mapRejection,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void MapRequest_MissionRetrySubmission_CopiesAllIdentityFields()
        {
            Guid matchId = Guid.NewGuid();
            Guid submissionId = Guid.NewGuid();
            Contract.MissionRetrySubmission submission = new Contract.MissionRetrySubmission
            {
                LobbyCode = LobbyCode,
                MatchId = matchId,
                MissionAttemptId = AttemptId,
                MissionRetrySubmissionId = submissionId,
                ExpectedMatchStateVersion = ExpectedVersion
            };

            MissionRetryRequest mapped = (MissionRetryRequest)InvokeStaticMapper(RetryMapperTypeName,
                MapRequestMethodName, submission);

            Assert.That(mapped.LobbyCode == LobbyCode && mapped.MatchId == matchId &&
                mapped.MissionAttemptId == AttemptId && mapped.MissionRetrySubmissionId == submissionId &&
                mapped.ExpectedMatchStateVersion == ExpectedVersion, Is.True);
        }

        [TestCaseSource(nameof(MissionRetryRejectionValues))]
        public void MapDecision_DeclaredMissionRetryRejection_PreservesSemanticName(
            MissionRetryRejectionReason rejectionReason)
        {
            MissionRetryConfirmation confirmation = new MissionRetryConfirmation
            {
                MissionRetrySubmissionId = Guid.NewGuid(),
                IsAccepted = false,
                HasRestartedMission = false,
                CommittedMatchStateVersion = ExpectedVersion,
                CurrentMissionAttemptId = AttemptId,
                RejectionReason = rejectionReason
            };

            Contract.MissionRetryDecision mapped =
                (Contract.MissionRetryDecision)InvokeStaticMapper(RetryMapperTypeName,
                    MapDecisionMethodName, confirmation);

            Assert.That(mapped.RejectionReason.ToString(), Is.EqualTo(rejectionReason.ToString()));
        }

        [Test]
        public void MapDecision_UndefinedMissionRetryRejection_ThrowsArgumentOutOfRangeException()
        {
            MissionRetryConfirmation confirmation = new MissionRetryConfirmation
            {
                RejectionReason = (MissionRetryRejectionReason)UndefinedEnumValue
            };

            TestDelegate mapDecision = () =>
                InvokeStaticMapper(RetryMapperTypeName, MapDecisionMethodName, confirmation);

            Assert.That(mapDecision,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(RadioMarkerValues))]
        public void MapSubmission_DeclaredRadioMarker_PreservesSemanticName(Contract.RadioCommunicationMarker marker)
        {
            Contract.RadioCommunicationSubmission submission = new Contract.RadioCommunicationSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = AttemptId,
                RadioCommunicationSubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = ExpectedVersion,
                CardId = CardId,
                SelectedMarker = marker
            };

            RadioCommunicationRequest mapped = (RadioCommunicationRequest)InvokeStaticMapper(RadioMapperTypeName,
                MapSubmissionMethodName, submission);

            Assert.That(mapped.SelectedMarker.ToString(), Is.EqualTo(marker.ToString()));
        }

        [TestCaseSource(nameof(RadioRejectionValues))]
        public void MapRejection_DeclaredRadioRejection_PreservesSemanticName(RadioCommunicationRejection rejection)
        {
            string expectedName = rejection.ToString();

            Contract.RadioCommunicationFailureReason mapped =
                (Contract.RadioCommunicationFailureReason)InvokeStaticMapper(RadioMapperTypeName,
                    MapRejectionMethodName, rejection);

            Assert.That(mapped.ToString(), Is.EqualTo(expectedName));
        }

        [Test]
        public void MapRejection_UndefinedRadioRejection_ThrowsArgumentOutOfRangeException()
        {
            RadioCommunicationRejection undefinedRejection = (RadioCommunicationRejection)UndefinedEnumValue;

            TestDelegate mapRejection = () =>
                InvokeStaticMapper(RadioMapperTypeName, MapRejectionMethodName, undefinedRejection);

            Assert.That(mapRejection,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        private static IEnumerable<Contract.MatchDepartureVoteOption> DepartureVoteOptionValues() =>
            Enum.GetValues(typeof(Contract.MatchDepartureVoteOption)).Cast<Contract.MatchDepartureVoteOption>();

        private static IEnumerable<MatchDepartureResolutionStatus> DepartureResolutionStatusValues() =>
            Enum.GetValues(typeof(MatchDepartureResolutionStatus)).Cast<MatchDepartureResolutionStatus>();

        private static IEnumerable<DepartureResolutionRejection> DepartureRejectionValues() =>
            Enum.GetValues(typeof(DepartureResolutionRejection)).Cast<DepartureResolutionRejection>();

        private static IEnumerable<Contract.DistressSignalActionType> DistressActionValues() =>
            Enum.GetValues(typeof(Contract.DistressSignalActionType)).Cast<Contract.DistressSignalActionType>();

        private static IEnumerable<DistressSignalRejection> DistressRejectionValues() =>
            Enum.GetValues(typeof(DistressSignalRejection)).Cast<DistressSignalRejection>();

        private static IEnumerable<ChatMessageRejectionReason> ChatRejectionReasonValues() =>
            Enum.GetValues(typeof(ChatMessageRejectionReason)).Cast<ChatMessageRejectionReason>();

        private static IEnumerable<ObjectiveDraftRejectionReason> ObjectiveDraftRejectionValues() =>
            Enum.GetValues(typeof(ObjectiveDraftRejectionReason)).Cast<ObjectiveDraftRejectionReason>();

        private static IEnumerable<MissionPreparationRejection> MissionPreparationRejectionValues() =>
            Enum.GetValues(typeof(MissionPreparationRejection)).Cast<MissionPreparationRejection>();

        private static IEnumerable<MissionRetryRejectionReason> MissionRetryRejectionValues() =>
            Enum.GetValues(typeof(MissionRetryRejectionReason)).Cast<MissionRetryRejectionReason>();

        private static IEnumerable<Contract.RadioCommunicationMarker> RadioMarkerValues() =>
            Enum.GetValues(typeof(Contract.RadioCommunicationMarker)).Cast<Contract.RadioCommunicationMarker>();

        private static IEnumerable<RadioCommunicationRejection> RadioRejectionValues() =>
            Enum.GetValues(typeof(RadioCommunicationRejection)).Cast<RadioCommunicationRejection>();

        private static object InvokeStaticMapper(string mapperTypeName, string methodName, object argument)
        {
            return InvokeStaticMapperWithTypes(mapperTypeName, methodName, new[] { argument.GetType() },
                new[] { argument });
        }

        private static object InvokeStaticMapperWithTypes(string mapperTypeName, string methodName,
            Type[] parameterTypes, object[] arguments)
        {
            Type mapperType = Assembly.Load(ServicesAssemblyName).GetType(mapperTypeName, true);
            MethodInfo method = mapperType.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic, null,
                parameterTypes, null);
            return method.Invoke(null, arguments);
        }
    }
}
