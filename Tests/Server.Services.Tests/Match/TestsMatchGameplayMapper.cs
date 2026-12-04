using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Xml;
using System.Xml.Linq;
using NUnit.Framework;
using AppModels = Application.Models;
using Contract = global::Services.DataContracts;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsMatchGameplayMapper
    {
        private const string GameplayNamespace = "http://schemas.datacontract.org/2004/07/Gameplay";
        public static IEnumerable<TestCaseData> ProjectionTypes()
        {
            yield return new TestCaseData("MapCardPlayDecision", "RejectionReason",
                typeof(AppModels.MatchRejectionReason));
            yield return new TestCaseData("MapSnapshot", "RadioMode", typeof(AppModels.RadioCommunicationMode));
            yield return new TestCaseData("MapPreparation", "Stage", typeof(AppModels.MissionPreparationStage));
            yield return new TestCaseData("MapObjective", "Token", typeof(AppModels.MissionObjectiveToken));
            yield return new TestCaseData("MapBlindResponse", "Response", typeof(AppModels.BlindObjectiveResponse));
            yield return new TestCaseData("MapRetry", "Status", typeof(AppModels.MissionRetryStatus));
            yield return new TestCaseData("MapTransition", "Status", typeof(AppModels.MissionTransitionStatus));
            yield return new TestCaseData("MapTransition", "Kind", typeof(AppModels.MissionTransitionKind));
            yield return new TestCaseData("MapRadioCommunication", "Marker",
                typeof(AppModels.RadioCommunicationMarker));
            yield return new TestCaseData("MapRadioAvailability", "FailureReason",
                typeof(AppModels.RadioCommunicationFailureReason));
            yield return new TestCaseData("MapDistressSignal", "AgreedDirection",
                typeof(AppModels.DistressPassDirection));
            yield return new TestCaseData("MapDistressSignal", "CurrentStep", typeof(AppModels.DistressSignalPhase));
        }

        public static IEnumerable<TestCaseData> ProjectionValues()
        {
            foreach (TestCaseData projection in ProjectionTypes())
            {
                Type sourceType = (Type)projection.Arguments[2];
                foreach (object sourceValue in Enum.GetValues(sourceType))
                {
                    yield return new TestCaseData(projection.Arguments[0], projection.Arguments[1],
                        sourceValue).SetName("{m}." + sourceType.Name + ".Projection." + sourceValue);
                }
            }
        }

        [TestCaseSource(nameof(ProjectionValues))]
        public void ProjectEnum_DeclaredValue_ReturnsContractType(string methodName, string propertyName,
            object sourceValue)
        {
            const string ExpectedNamespace = "Services.DataContracts";

            object projected = ProjectEnum(methodName, propertyName, sourceValue);

            Assert.That(projected.GetType().Namespace, Is.EqualTo(ExpectedNamespace));
        }

        [TestCaseSource(nameof(ProjectionValues))]
        public void ProjectEnum_DeclaredValue_PreservesSemanticName(string methodName, string propertyName,
            object sourceValue)
        {
            string expectedName = sourceValue.ToString();

            object projected = ProjectEnum(methodName, propertyName, sourceValue);

            Assert.That(projected.ToString(), Is.EqualTo(expectedName));
        }

        [TestCaseSource(nameof(ProjectionTypes))]
        public void ProjectEnum_UndefinedValue_RejectsUndefinedEnum(string methodName, string propertyName,
            Type sourceType)
        {
            object unknownValue = Enum.ToObject(sourceType, int.MinValue);
            string parameterName = char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);

            TestDelegate projectUnknownValue = () => ProjectEnum(methodName, propertyName, unknownValue);

            Assert.That(projectUnknownValue,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(ProjectionTypes))]
        public void ProjectEnum_UndefinedValue_IdentifiesInvalidParameter(string methodName, string propertyName,
            Type sourceType)
        {
            object unknownValue = Enum.ToObject(sourceType, int.MinValue);
            string parameterName = char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);

            TestDelegate projectUnknownValue = () => ProjectEnum(methodName, propertyName, unknownValue);

            Assert.That(projectUnknownValue,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.Property("ParamName")
                .EqualTo(parameterName));
        }

        [TestCase("MatchRejectionReason", "None", 0)]
        [TestCase("MatchRejectionReason", "MatchUnavailable", 1)]
        [TestCase("MatchRejectionReason", "ParticipantNotAllowed", 2)]
        [TestCase("MatchRejectionReason", "InvalidSubmission", 3)]
        [TestCase("MatchRejectionReason", "SubmissionIdentityReused", 4)]
        [TestCase("MatchRejectionReason", "StaleMatchState", 5)]
        [TestCase("MatchRejectionReason", "NotPlayerTurn", 6)]
        [TestCase("MatchRejectionReason", "CardNotInHand", 7)]
        [TestCase("MatchRejectionReason", "MustFollowLeadSuit", 8)]
        [TestCase("MatchRejectionReason", "DealCompleted", 9)]
        [TestCase("MatchRejectionReason", "SubmissionCapacityReached", 10)]
        [TestCase("MatchRejectionReason", "MissionPreparationRequired", 11)]
        [TestCase("MatchRejectionReason", "MissionAttemptFinished", 12)]
        [TestCase("MatchRejectionReason", "WrongMissionAttempt", 13)]
        [TestCase("RadioCommunicationMode", "Standard", 0)]
        [TestCase("RadioCommunicationMode", "Interference", 1)]
        [TestCase("RadioCommunicationMode", "DisruptionUntilTrick2", 2)]
        [TestCase("RadioCommunicationMode", "DisruptionUntilTrick3", 3)]
        [TestCase("MissionPreparationStage", "None", 0)]
        [TestCase("MissionPreparationStage", "RoleSelection", 1)]
        [TestCase("MissionPreparationStage", "BlindResponses", 2)]
        [TestCase("MissionPreparationStage", "AssigneeSelection", 3)]
        [TestCase("MissionPreparationStage", "ObjectiveDrafting", 4)]
        [TestCase("MissionPreparationStage", "PlayingTricks", 5)]
        [TestCase("MissionPreparationStage", "Finished", 6)]
        [TestCase("MissionPreparationStage", "HeartNineIdentification", 7)]
        [TestCase("MissionPreparationStage", "TrickDistributionSelection", 8)]
        [TestCase("MissionObjectiveToken", "None", 0)]
        [TestCase("MissionObjectiveToken", "OrderOne", 1)]
        [TestCase("MissionObjectiveToken", "OrderTwo", 2)]
        [TestCase("MissionObjectiveToken", "OrderThree", 3)]
        [TestCase("MissionObjectiveToken", "OrderFour", 4)]
        [TestCase("MissionObjectiveToken", "OrderFive", 5)]
        [TestCase("MissionObjectiveToken", "ArrowOne", 6)]
        [TestCase("MissionObjectiveToken", "ArrowTwo", 7)]
        [TestCase("MissionObjectiveToken", "ArrowThree", 8)]
        [TestCase("MissionObjectiveToken", "ArrowFour", 9)]
        [TestCase("MissionObjectiveToken", "Omega", 10)]
        [TestCase("BlindObjectiveResponse", "Pending", 0)]
        [TestCase("BlindObjectiveResponse", "Yes", 1)]
        [TestCase("BlindObjectiveResponse", "No", 2)]
        [TestCase("MissionRetryStatus", "Inactive", 0)]
        [TestCase("MissionRetryStatus", "WaitingForParticipants", 1)]
        [TestCase("MissionRetryStatus", "CountingDown", 2)]
        [TestCase("MissionRetryStatus", "Preparing", 3)]
        [TestCase("MissionRetryStatus", "PreparationFailed", 4)]
        [TestCase("MissionRetryStatus", "AttemptLimitReached", 5)]
        [TestCase("MissionTransitionStatus", "Inactive", 0)]
        [TestCase("MissionTransitionStatus", "WaitingForParticipants", 1)]
        [TestCase("MissionTransitionStatus", "CountingDown", 2)]
        [TestCase("MissionTransitionStatus", "Preparing", 3)]
        [TestCase("MissionTransitionStatus", "PreparationFailed", 4)]
        [TestCase("MissionTransitionStatus", "AttemptLimitReached", 5)]
        [TestCase("MissionTransitionStatus", "CampaignCompleted", 6)]
        [TestCase("MissionTransitionStatus", "MissionUnavailable", 7)]
        [TestCase("MissionTransitionKind", "None", 0)]
        [TestCase("MissionTransitionKind", "RetryCurrentMission", 1)]
        [TestCase("MissionTransitionKind", "AdvanceToNextMission", 2)]
        [TestCase("RadioCommunicationMarker", "None", 0)]
        [TestCase("RadioCommunicationMarker", "Highest", 1)]
        [TestCase("RadioCommunicationMarker", "Only", 2)]
        [TestCase("RadioCommunicationMarker", "Lowest", 3)]
        [TestCase("RadioCommunicationMarker", "Hidden", 4)]
        [TestCase("RadioCommunicationFailureReason", "None", 0)]
        [TestCase("RadioCommunicationFailureReason", "InvalidSubmission", 1)]
        [TestCase("RadioCommunicationFailureReason", "MatchUnavailable", 2)]
        [TestCase("RadioCommunicationFailureReason", "ParticipantNotAllowed", 3)]
        [TestCase("RadioCommunicationFailureReason", "WrongMissionAttempt", 4)]
        [TestCase("RadioCommunicationFailureReason", "SubmissionIdentityReused", 5)]
        [TestCase("RadioCommunicationFailureReason", "StaleMatchState", 6)]
        [TestCase("RadioCommunicationFailureReason", "MissionPreparationRequired", 7)]
        [TestCase("RadioCommunicationFailureReason", "MissionAttemptFinished", 8)]
        [TestCase("RadioCommunicationFailureReason", "CardNotInHand", 9)]
        [TestCase("RadioCommunicationFailureReason", "SpecialCardNotAllowed", 10)]
        [TestCase("RadioCommunicationFailureReason", "AlreadyCommunicatedThisAttempt", 11)]
        [TestCase("RadioCommunicationFailureReason", "CannotCommunicateDuringActiveTrick", 12)]
        [TestCase("RadioCommunicationFailureReason", "InvalidTokenPositionForCard", 13)]
        [TestCase("RadioCommunicationFailureReason", "RequestLimitReached", 14)]
        [TestCase("RadioCommunicationFailureReason", "OperationUnavailable", 15)]
        [TestCase("RadioCommunicationFailureReason", "DisruptedUntilTrick", 16)]
        [TestCase("RadioCommunicationFailureReason", "SilencedByCaptain", 17)]
        [TestCase("DistressPassDirection", "None", 0)]
        [TestCase("DistressPassDirection", "Left", 1)]
        [TestCase("DistressPassDirection", "Right", 2)]
        [TestCase("DistressSignalPhase", "None", 0)]
        [TestCase("DistressSignalPhase", "VotingToUse", 1)]
        [TestCase("DistressSignalPhase", "VotingDirection", 2)]
        [TestCase("DistressSignalPhase", "SelectingCard", 3)]
        [TestCase("DistressSignalPhase", "Completed", 4)]
        public void Serialize_ContractEnum_PreservesPublishedNumber(string typeName, string memberName,
            int publishedValue)
        {
            Type contractType = typeof(Contract.PlayerMatchSnapshot).Assembly
                .GetType("Services.DataContracts." + typeName, true);

            object contractValue = Enum.Parse(contractType, memberName);

            Assert.That(Convert.ToInt32(contractValue), Is.EqualTo(publishedValue));
        }

        [TestCase("MatchRejectionReason", "None", 0)]
        [TestCase("MatchRejectionReason", "MatchUnavailable", 1)]
        [TestCase("MatchRejectionReason", "ParticipantNotAllowed", 2)]
        [TestCase("MatchRejectionReason", "InvalidSubmission", 3)]
        [TestCase("MatchRejectionReason", "SubmissionIdentityReused", 4)]
        [TestCase("MatchRejectionReason", "StaleMatchState", 5)]
        [TestCase("MatchRejectionReason", "NotPlayerTurn", 6)]
        [TestCase("MatchRejectionReason", "CardNotInHand", 7)]
        [TestCase("MatchRejectionReason", "MustFollowLeadSuit", 8)]
        [TestCase("MatchRejectionReason", "DealCompleted", 9)]
        [TestCase("MatchRejectionReason", "SubmissionCapacityReached", 10)]
        [TestCase("MatchRejectionReason", "MissionPreparationRequired", 11)]
        [TestCase("MatchRejectionReason", "MissionAttemptFinished", 12)]
        [TestCase("MatchRejectionReason", "WrongMissionAttempt", 13)]
        [TestCase("RadioCommunicationMode", "Standard", 0)]
        [TestCase("RadioCommunicationMode", "Interference", 1)]
        [TestCase("RadioCommunicationMode", "DisruptionUntilTrick2", 2)]
        [TestCase("RadioCommunicationMode", "DisruptionUntilTrick3", 3)]
        [TestCase("MissionPreparationStage", "None", 0)]
        [TestCase("MissionPreparationStage", "RoleSelection", 1)]
        [TestCase("MissionPreparationStage", "BlindResponses", 2)]
        [TestCase("MissionPreparationStage", "AssigneeSelection", 3)]
        [TestCase("MissionPreparationStage", "ObjectiveDrafting", 4)]
        [TestCase("MissionPreparationStage", "PlayingTricks", 5)]
        [TestCase("MissionPreparationStage", "Finished", 6)]
        [TestCase("MissionPreparationStage", "HeartNineIdentification", 7)]
        [TestCase("MissionPreparationStage", "TrickDistributionSelection", 8)]
        [TestCase("MissionObjectiveToken", "None", 0)]
        [TestCase("MissionObjectiveToken", "OrderOne", 1)]
        [TestCase("MissionObjectiveToken", "OrderTwo", 2)]
        [TestCase("MissionObjectiveToken", "OrderThree", 3)]
        [TestCase("MissionObjectiveToken", "OrderFour", 4)]
        [TestCase("MissionObjectiveToken", "OrderFive", 5)]
        [TestCase("MissionObjectiveToken", "ArrowOne", 6)]
        [TestCase("MissionObjectiveToken", "ArrowTwo", 7)]
        [TestCase("MissionObjectiveToken", "ArrowThree", 8)]
        [TestCase("MissionObjectiveToken", "ArrowFour", 9)]
        [TestCase("MissionObjectiveToken", "Omega", 10)]
        [TestCase("BlindObjectiveResponse", "Pending", 0)]
        [TestCase("BlindObjectiveResponse", "Yes", 1)]
        [TestCase("BlindObjectiveResponse", "No", 2)]
        [TestCase("MissionRetryStatus", "Inactive", 0)]
        [TestCase("MissionRetryStatus", "WaitingForParticipants", 1)]
        [TestCase("MissionRetryStatus", "CountingDown", 2)]
        [TestCase("MissionRetryStatus", "Preparing", 3)]
        [TestCase("MissionRetryStatus", "PreparationFailed", 4)]
        [TestCase("MissionRetryStatus", "AttemptLimitReached", 5)]
        [TestCase("MissionTransitionStatus", "Inactive", 0)]
        [TestCase("MissionTransitionStatus", "WaitingForParticipants", 1)]
        [TestCase("MissionTransitionStatus", "CountingDown", 2)]
        [TestCase("MissionTransitionStatus", "Preparing", 3)]
        [TestCase("MissionTransitionStatus", "PreparationFailed", 4)]
        [TestCase("MissionTransitionStatus", "AttemptLimitReached", 5)]
        [TestCase("MissionTransitionStatus", "CampaignCompleted", 6)]
        [TestCase("MissionTransitionStatus", "MissionUnavailable", 7)]
        [TestCase("MissionTransitionKind", "None", 0)]
        [TestCase("MissionTransitionKind", "RetryCurrentMission", 1)]
        [TestCase("MissionTransitionKind", "AdvanceToNextMission", 2)]
        [TestCase("RadioCommunicationMarker", "None", 0)]
        [TestCase("RadioCommunicationMarker", "Highest", 1)]
        [TestCase("RadioCommunicationMarker", "Only", 2)]
        [TestCase("RadioCommunicationMarker", "Lowest", 3)]
        [TestCase("RadioCommunicationMarker", "Hidden", 4)]
        [TestCase("RadioCommunicationFailureReason", "None", 0)]
        [TestCase("RadioCommunicationFailureReason", "InvalidSubmission", 1)]
        [TestCase("RadioCommunicationFailureReason", "MatchUnavailable", 2)]
        [TestCase("RadioCommunicationFailureReason", "ParticipantNotAllowed", 3)]
        [TestCase("RadioCommunicationFailureReason", "WrongMissionAttempt", 4)]
        [TestCase("RadioCommunicationFailureReason", "SubmissionIdentityReused", 5)]
        [TestCase("RadioCommunicationFailureReason", "StaleMatchState", 6)]
        [TestCase("RadioCommunicationFailureReason", "MissionPreparationRequired", 7)]
        [TestCase("RadioCommunicationFailureReason", "MissionAttemptFinished", 8)]
        [TestCase("RadioCommunicationFailureReason", "CardNotInHand", 9)]
        [TestCase("RadioCommunicationFailureReason", "SpecialCardNotAllowed", 10)]
        [TestCase("RadioCommunicationFailureReason", "AlreadyCommunicatedThisAttempt", 11)]
        [TestCase("RadioCommunicationFailureReason", "CannotCommunicateDuringActiveTrick", 12)]
        [TestCase("RadioCommunicationFailureReason", "InvalidTokenPositionForCard", 13)]
        [TestCase("RadioCommunicationFailureReason", "RequestLimitReached", 14)]
        [TestCase("RadioCommunicationFailureReason", "OperationUnavailable", 15)]
        [TestCase("RadioCommunicationFailureReason", "DisruptedUntilTrick", 16)]
        [TestCase("RadioCommunicationFailureReason", "SilencedByCaptain", 17)]
        [TestCase("DistressPassDirection", "None", 0)]
        [TestCase("DistressPassDirection", "Left", 1)]
        [TestCase("DistressPassDirection", "Right", 2)]
        [TestCase("DistressSignalPhase", "None", 0)]
        [TestCase("DistressSignalPhase", "VotingToUse", 1)]
        [TestCase("DistressSignalPhase", "VotingDirection", 2)]
        [TestCase("DistressSignalPhase", "SelectingCard", 3)]
        [TestCase("DistressSignalPhase", "Completed", 4)]
        public void Serialize_ContractEnum_PreservesXmlIdentity(string typeName, string memberName, int publishedValue)
        {
            Type contractType = typeof(Contract.PlayerMatchSnapshot).Assembly
                .GetType("Services.DataContracts." + typeName, true);
            object contractValue = Enum.Parse(contractType, memberName);
            var serializer = new DataContractSerializer(contractType);
            string serializedXml;
            using (var textWriter = new StringWriter())
            {
                using (XmlWriter xmlWriter = XmlWriter.Create(textWriter))
                {
                    serializer.WriteObject(xmlWriter, contractValue);
                }
                serializedXml = textWriter.ToString();
            }

            XDocument document = XDocument.Parse(serializedXml);

            Assert.That(document.Root.Name, Is.EqualTo(XName.Get(typeName, GameplayNamespace)));
        }

        [TestCase("MatchRejectionReason", "None", 0)]
        [TestCase("MatchRejectionReason", "MatchUnavailable", 1)]
        [TestCase("MatchRejectionReason", "ParticipantNotAllowed", 2)]
        [TestCase("MatchRejectionReason", "InvalidSubmission", 3)]
        [TestCase("MatchRejectionReason", "SubmissionIdentityReused", 4)]
        [TestCase("MatchRejectionReason", "StaleMatchState", 5)]
        [TestCase("MatchRejectionReason", "NotPlayerTurn", 6)]
        [TestCase("MatchRejectionReason", "CardNotInHand", 7)]
        [TestCase("MatchRejectionReason", "MustFollowLeadSuit", 8)]
        [TestCase("MatchRejectionReason", "DealCompleted", 9)]
        [TestCase("MatchRejectionReason", "SubmissionCapacityReached", 10)]
        [TestCase("MatchRejectionReason", "MissionPreparationRequired", 11)]
        [TestCase("MatchRejectionReason", "MissionAttemptFinished", 12)]
        [TestCase("MatchRejectionReason", "WrongMissionAttempt", 13)]
        [TestCase("RadioCommunicationMode", "Standard", 0)]
        [TestCase("RadioCommunicationMode", "Interference", 1)]
        [TestCase("RadioCommunicationMode", "DisruptionUntilTrick2", 2)]
        [TestCase("RadioCommunicationMode", "DisruptionUntilTrick3", 3)]
        [TestCase("MissionPreparationStage", "None", 0)]
        [TestCase("MissionPreparationStage", "RoleSelection", 1)]
        [TestCase("MissionPreparationStage", "BlindResponses", 2)]
        [TestCase("MissionPreparationStage", "AssigneeSelection", 3)]
        [TestCase("MissionPreparationStage", "ObjectiveDrafting", 4)]
        [TestCase("MissionPreparationStage", "PlayingTricks", 5)]
        [TestCase("MissionPreparationStage", "Finished", 6)]
        [TestCase("MissionPreparationStage", "HeartNineIdentification", 7)]
        [TestCase("MissionPreparationStage", "TrickDistributionSelection", 8)]
        [TestCase("MissionObjectiveToken", "None", 0)]
        [TestCase("MissionObjectiveToken", "OrderOne", 1)]
        [TestCase("MissionObjectiveToken", "OrderTwo", 2)]
        [TestCase("MissionObjectiveToken", "OrderThree", 3)]
        [TestCase("MissionObjectiveToken", "OrderFour", 4)]
        [TestCase("MissionObjectiveToken", "OrderFive", 5)]
        [TestCase("MissionObjectiveToken", "ArrowOne", 6)]
        [TestCase("MissionObjectiveToken", "ArrowTwo", 7)]
        [TestCase("MissionObjectiveToken", "ArrowThree", 8)]
        [TestCase("MissionObjectiveToken", "ArrowFour", 9)]
        [TestCase("MissionObjectiveToken", "Omega", 10)]
        [TestCase("BlindObjectiveResponse", "Pending", 0)]
        [TestCase("BlindObjectiveResponse", "Yes", 1)]
        [TestCase("BlindObjectiveResponse", "No", 2)]
        [TestCase("MissionRetryStatus", "Inactive", 0)]
        [TestCase("MissionRetryStatus", "WaitingForParticipants", 1)]
        [TestCase("MissionRetryStatus", "CountingDown", 2)]
        [TestCase("MissionRetryStatus", "Preparing", 3)]
        [TestCase("MissionRetryStatus", "PreparationFailed", 4)]
        [TestCase("MissionRetryStatus", "AttemptLimitReached", 5)]
        [TestCase("MissionTransitionStatus", "Inactive", 0)]
        [TestCase("MissionTransitionStatus", "WaitingForParticipants", 1)]
        [TestCase("MissionTransitionStatus", "CountingDown", 2)]
        [TestCase("MissionTransitionStatus", "Preparing", 3)]
        [TestCase("MissionTransitionStatus", "PreparationFailed", 4)]
        [TestCase("MissionTransitionStatus", "AttemptLimitReached", 5)]
        [TestCase("MissionTransitionStatus", "CampaignCompleted", 6)]
        [TestCase("MissionTransitionStatus", "MissionUnavailable", 7)]
        [TestCase("MissionTransitionKind", "None", 0)]
        [TestCase("MissionTransitionKind", "RetryCurrentMission", 1)]
        [TestCase("MissionTransitionKind", "AdvanceToNextMission", 2)]
        [TestCase("RadioCommunicationMarker", "None", 0)]
        [TestCase("RadioCommunicationMarker", "Highest", 1)]
        [TestCase("RadioCommunicationMarker", "Only", 2)]
        [TestCase("RadioCommunicationMarker", "Lowest", 3)]
        [TestCase("RadioCommunicationMarker", "Hidden", 4)]
        [TestCase("RadioCommunicationFailureReason", "None", 0)]
        [TestCase("RadioCommunicationFailureReason", "InvalidSubmission", 1)]
        [TestCase("RadioCommunicationFailureReason", "MatchUnavailable", 2)]
        [TestCase("RadioCommunicationFailureReason", "ParticipantNotAllowed", 3)]
        [TestCase("RadioCommunicationFailureReason", "WrongMissionAttempt", 4)]
        [TestCase("RadioCommunicationFailureReason", "SubmissionIdentityReused", 5)]
        [TestCase("RadioCommunicationFailureReason", "StaleMatchState", 6)]
        [TestCase("RadioCommunicationFailureReason", "MissionPreparationRequired", 7)]
        [TestCase("RadioCommunicationFailureReason", "MissionAttemptFinished", 8)]
        [TestCase("RadioCommunicationFailureReason", "CardNotInHand", 9)]
        [TestCase("RadioCommunicationFailureReason", "SpecialCardNotAllowed", 10)]
        [TestCase("RadioCommunicationFailureReason", "AlreadyCommunicatedThisAttempt", 11)]
        [TestCase("RadioCommunicationFailureReason", "CannotCommunicateDuringActiveTrick", 12)]
        [TestCase("RadioCommunicationFailureReason", "InvalidTokenPositionForCard", 13)]
        [TestCase("RadioCommunicationFailureReason", "RequestLimitReached", 14)]
        [TestCase("RadioCommunicationFailureReason", "OperationUnavailable", 15)]
        [TestCase("RadioCommunicationFailureReason", "DisruptedUntilTrick", 16)]
        [TestCase("RadioCommunicationFailureReason", "SilencedByCaptain", 17)]
        [TestCase("DistressPassDirection", "None", 0)]
        [TestCase("DistressPassDirection", "Left", 1)]
        [TestCase("DistressPassDirection", "Right", 2)]
        [TestCase("DistressSignalPhase", "None", 0)]
        [TestCase("DistressSignalPhase", "VotingToUse", 1)]
        [TestCase("DistressSignalPhase", "VotingDirection", 2)]
        [TestCase("DistressSignalPhase", "SelectingCard", 3)]
        [TestCase("DistressSignalPhase", "Completed", 4)]
        public void Serialize_ContractEnum_PreservesMemberName(string typeName, string memberName, int publishedValue)
        {
            Type contractType = typeof(Contract.PlayerMatchSnapshot).Assembly
                .GetType("Services.DataContracts." + typeName, true);
            object contractValue = Enum.Parse(contractType, memberName);
            var serializer = new DataContractSerializer(contractType);
            string serializedXml;
            using (var textWriter = new StringWriter())
            {
                using (XmlWriter xmlWriter = XmlWriter.Create(textWriter))
                {
                    serializer.WriteObject(xmlWriter, contractValue);
                }
                serializedXml = textWriter.ToString();
            }

            XDocument document = XDocument.Parse(serializedXml);

            Assert.That(document.Root.Value, Is.EqualTo(memberName));
        }

        public static IEnumerable<AppModels.MissionEvaluationFailureReason> FailureReasons()
        {
            return Enum.GetValues(typeof(AppModels.MissionEvaluationFailureReason))
                .Cast<AppModels.MissionEvaluationFailureReason>();
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesAttemptId(AppModels.MissionEvaluationFailureReason reason)
        {
            AppModels.PlayerMatchSnapshot snapshot = CreateEvaluationSnapshot(reason);

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.MissionAttemptId, Is.EqualTo(7));
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesTrickNumber(AppModels.MissionEvaluationFailureReason reason)
        {
            AppModels.PlayerMatchSnapshot snapshot = CreateEvaluationSnapshot(reason);

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.LastEvaluatedTrickNumber, Is.EqualTo(3));
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesAttemptStatus(AppModels.MissionEvaluationFailureReason reason)
        {
            AppModels.PlayerMatchSnapshot snapshot = CreateEvaluationSnapshot(reason);

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.MissionAttemptStatus,
                Is.EqualTo(Contract.MissionAttemptEvaluationStatus.Failed));
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesFailureReason(AppModels.MissionEvaluationFailureReason reason)
        {
            AppModels.PlayerMatchSnapshot snapshot = CreateEvaluationSnapshot(reason);

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.MissionFailureReason.ToString(), Is.EqualTo(reason.ToString()));
        }

        [Test]
        public void MapSnapshot_NoEvaluation_PreservesAbsence()
        {
            var snapshot = new AppModels.PlayerMatchSnapshot();

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation, Is.Null);
        }

        private static AppModels.PlayerMatchSnapshot CreateEvaluationSnapshot(
            AppModels.MissionEvaluationFailureReason reason)
        {
            return new AppModels.PlayerMatchSnapshot
            {
                MissionEvaluation = new AppModels.MissionEvaluationSnapshot
                {
                    MissionAttemptId = 7,
                    LastEvaluatedTrickNumber = 3,
                    MissionAttemptStatus = AppModels.MissionAttemptEvaluationStatus.Failed,
                    MissionFailureReason = reason
                }
            };
        }

        private static Contract.PlayerMatchSnapshot MapSnapshot(AppModels.PlayerMatchSnapshot snapshot)
        {
            Type mapper = typeof(global::Services.Services.LobbyService).Assembly
                .GetType("Services.Mapping.MatchGameplayMapper", true);
            return (Contract.PlayerMatchSnapshot)mapper.GetMethod("MapSnapshot",
                BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { snapshot });
        }

        private static object ProjectEnum(string methodName, string propertyName, object sourceValue)
        {
            Type mapperType = typeof(global::Services.Services.LobbyService).Assembly
                .GetType("Services.Mapping.MatchGameplayMapper", true);
            MethodInfo projection = mapperType.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
            object applicationModel = Activator.CreateInstance(projection.GetParameters()[0].ParameterType);
            applicationModel.GetType().GetProperty(propertyName).SetValue(applicationModel, sourceValue);
            object contractModel = projection.Invoke(null, new[] { applicationModel });
            return contractModel.GetType().GetProperty(propertyName).GetValue(contractModel);
        }
    }
}
