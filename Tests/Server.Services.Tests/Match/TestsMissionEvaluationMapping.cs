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
    public sealed class TestsMissionEvaluationMapping
    {
        private const string GameplayNamespace = "http://schemas.datacontract.org/2004/07/Gameplay";
        public static IEnumerable<TestCaseData> EvaluationValues()
        {
            foreach (bool isContractBoundary in new[]
            {
                false,
                true
            })
            {
                Type mapper = GetMapper(isContractBoundary);
                foreach (string name in new[]
                {
                    "MapObjectiveStatus",
                    "MapAttemptStatus",
                    "MapFailureReason"
                })
                {
                    Type sourceType = mapper.GetMethod(name,
                        BindingFlags.Static | BindingFlags.NonPublic).GetParameters()[0].ParameterType;
                    foreach (object value in Enum.GetValues(sourceType))
                    {
                        yield return new TestCaseData(isContractBoundary, name,
                            value).SetName(mapper.Name + "." + name + "." + value);
                    }
                }
            }
        }

        [TestCaseSource(nameof(EvaluationValues))]
        public void MapEnum_DeclaredValue_PreservesSemanticName(bool isContractBoundary, string methodName,
            object value)
        {
            MethodInfo method = GetMapper(isContractBoundary).GetMethod(methodName,
                BindingFlags.Static | BindingFlags.NonPublic);
            string expectedName = Enum.GetName(value.GetType(), value);

            object actual = method.Invoke(null, new[] { value });

            Assert.That(Enum.GetName(method.ReturnType, actual), Is.EqualTo(expectedName));
        }

        [TestCase(false, "MapObjectiveStatus")]
        [TestCase(false, "MapAttemptStatus")]
        [TestCase(false, "MapFailureReason")]
        [TestCase(true, "MapObjectiveStatus")]
        [TestCase(true, "MapAttemptStatus")]
        [TestCase(true, "MapFailureReason")]
        public void MapEnum_UndefinedValue_RejectsInvalidValue(bool isContractBoundary, string methodName)
        {
            MethodInfo mappingMethod = GetMapper(isContractBoundary).GetMethod(methodName,
                BindingFlags.Static | BindingFlags.NonPublic);
            Type sourceType = mappingMethod.GetParameters()[0].ParameterType;
            object unknownValue = Enum.ToObject(sourceType, int.MinValue);

            TestDelegate mapUnknownValue = () => mappingMethod.Invoke(null, new[] { unknownValue });

            Assert.That(mapUnknownValue,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(false, "MapObjectiveStatus")]
        [TestCase(false, "MapAttemptStatus")]
        [TestCase(false, "MapFailureReason")]
        [TestCase(true, "MapObjectiveStatus")]
        [TestCase(true, "MapAttemptStatus")]
        [TestCase(true, "MapFailureReason")]
        public void MapEnum_UndefinedValue_IdentifiesInvalidParameter(bool isContractBoundary, string methodName)
        {
            MethodInfo mappingMethod = GetMapper(isContractBoundary).GetMethod(methodName,
                BindingFlags.Static | BindingFlags.NonPublic);
            Type sourceType = mappingMethod.GetParameters()[0].ParameterType;
            object unknownValue = Enum.ToObject(sourceType, int.MinValue);

            TestDelegate mapUnknownValue = () => mappingMethod.Invoke(null, new[] { unknownValue });

            Assert.That(mapUnknownValue,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.Property("ParamName")
                .EqualTo(mappingMethod.GetParameters()[0].Name));
        }

        [TestCase("MissionObjectiveStatus", "Pending", 0)]
        [TestCase("MissionObjectiveStatus", "Completed", 1)]
        [TestCase("MissionObjectiveStatus", "Failed", 2)]
        [TestCase("MissionAttemptEvaluationStatus", "NotEvaluated", 0)]
        [TestCase("MissionAttemptEvaluationStatus", "InProgress", 1)]
        [TestCase("MissionAttemptEvaluationStatus", "Succeeded", 2)]
        [TestCase("MissionAttemptEvaluationStatus", "Failed", 3)]
        [TestCase("MissionEvaluationFailureReason", "None", 0)]
        [TestCase("MissionEvaluationFailureReason", "ObjectiveCapturedByWrongSeat", 1)]
        [TestCase("MissionEvaluationFailureReason", "MultipleOrderedTokensInSameTrick", 2)]
        [TestCase("MissionEvaluationFailureReason", "MultipleArrowTokensInSameTrick", 3)]
        [TestCase("MissionEvaluationFailureReason", "OmegaSimultaneousCompletion", 4)]
        [TestCase("MissionEvaluationFailureReason", "PrecedingOrderTokenNotCompleted", 5)]
        [TestCase("MissionEvaluationFailureReason", "PrecedingArrowTokenNotCompleted", 6)]
        [TestCase("MissionEvaluationFailureReason", "OmegaObjectiveNotCompletedLast", 7)]
        [TestCase("MissionEvaluationFailureReason", "ObjectivesIncompleteAtMissionEnd", 8)]
        [TestCase("MissionEvaluationFailureReason", "Mission48OmegaNotInLastTrick", 9)]
        [TestCase("MissionEvaluationFailureReason", "Mission48PendingNonOmegaBeforeLastTrick", 10)]
        [TestCase("MissionEvaluationFailureReason", "SpecialMissionConstraint", 11)]
        [TestCase("MissionEvaluationFailureReason", "AllParticipantsWonAtLeastOneTrick", 12)]
        [TestCase("MissionEvaluationFailureReason", "NormalOneDidNotWinTrick", 13)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardLostTrick", 14)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardsDidNotWinAllRequiredTricks", 15)]
        [TestCase("MissionEvaluationFailureReason", "NormalNineWonTrick", 16)]
        [TestCase("MissionEvaluationFailureReason", "InsufficientNormalOneWinningTricks", 17)]
        [TestCase("MissionEvaluationFailureReason", "WonTrickDifferenceExceeded", 18)]
        [TestCase("MissionEvaluationFailureReason", "SingleTrickWinnerUnassigned", 19)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantWonWithSpecialCard", 20)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantWonMultipleTricks", 21)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantDidNotWinExactlyOneTrick", 22)]
        [TestCase("MissionEvaluationFailureReason", "CaptainDidNotWinFirstTrick", 23)]
        [TestCase("MissionEvaluationFailureReason", "CaptainDidNotWinLastTrick", 24)]
        [TestCase("MissionEvaluationFailureReason", "FirstAndLastWinnerUnassigned", 25)]
        [TestCase("MissionEvaluationFailureReason", "FirstTrickWonByWrongParticipant", 26)]
        [TestCase("MissionEvaluationFailureReason", "FirstTrickWonWithSpecialCard", 27)]
        [TestCase("MissionEvaluationFailureReason", "IntermediateTrickWonBySelectedParticipant", 28)]
        [TestCase("MissionEvaluationFailureReason", "LastTrickWonByWrongParticipant", 29)]
        [TestCase("MissionEvaluationFailureReason", "LastTrickWonWithSpecialCard", 30)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardWinningOrderViolated", 31)]
        [TestCase("MissionEvaluationFailureReason", "HeartNineOwnerUnidentified", 32)]
        [TestCase("MissionEvaluationFailureReason", "HeartCapturedByWrongParticipant", 33)]
        [TestCase("MissionEvaluationFailureReason", "HeartCardsNotAllCaptured", 34)]
        [TestCase("MissionEvaluationFailureReason", "TrickDistributionUnassigned", 35)]
        [TestCase("MissionEvaluationFailureReason", "InitialTricksWonByWrongParticipant", 36)]
        [TestCase("MissionEvaluationFailureReason", "InitialTrickWinnerWonExtra", 37)]
        [TestCase("MissionEvaluationFailureReason", "FinalTrickWinnerWonEarly", 38)]
        [TestCase("MissionEvaluationFailureReason", "FinalTrickWonByWrongParticipant", 39)]
        [TestCase("MissionEvaluationFailureReason", "RemainingParticipantWonNoTrick", 40)]
        public void Serialize_EvaluationEnum_PreservesPublishedNumber(string typeName, string memberName,
            int publishedValue)
        {
            Type type = typeof(Contract.MissionEvaluationSnapshot).Assembly
                .GetType("Services.DataContracts." + typeName, true);

            object value = Enum.Parse(type, memberName);

            Assert.That(Convert.ToInt32(value), Is.EqualTo(publishedValue));
        }

        [TestCase("MissionObjectiveStatus", "Pending", 0)]
        [TestCase("MissionObjectiveStatus", "Completed", 1)]
        [TestCase("MissionObjectiveStatus", "Failed", 2)]
        [TestCase("MissionAttemptEvaluationStatus", "NotEvaluated", 0)]
        [TestCase("MissionAttemptEvaluationStatus", "InProgress", 1)]
        [TestCase("MissionAttemptEvaluationStatus", "Succeeded", 2)]
        [TestCase("MissionAttemptEvaluationStatus", "Failed", 3)]
        [TestCase("MissionEvaluationFailureReason", "None", 0)]
        [TestCase("MissionEvaluationFailureReason", "ObjectiveCapturedByWrongSeat", 1)]
        [TestCase("MissionEvaluationFailureReason", "MultipleOrderedTokensInSameTrick", 2)]
        [TestCase("MissionEvaluationFailureReason", "MultipleArrowTokensInSameTrick", 3)]
        [TestCase("MissionEvaluationFailureReason", "OmegaSimultaneousCompletion", 4)]
        [TestCase("MissionEvaluationFailureReason", "PrecedingOrderTokenNotCompleted", 5)]
        [TestCase("MissionEvaluationFailureReason", "PrecedingArrowTokenNotCompleted", 6)]
        [TestCase("MissionEvaluationFailureReason", "OmegaObjectiveNotCompletedLast", 7)]
        [TestCase("MissionEvaluationFailureReason", "ObjectivesIncompleteAtMissionEnd", 8)]
        [TestCase("MissionEvaluationFailureReason", "Mission48OmegaNotInLastTrick", 9)]
        [TestCase("MissionEvaluationFailureReason", "Mission48PendingNonOmegaBeforeLastTrick", 10)]
        [TestCase("MissionEvaluationFailureReason", "SpecialMissionConstraint", 11)]
        [TestCase("MissionEvaluationFailureReason", "AllParticipantsWonAtLeastOneTrick", 12)]
        [TestCase("MissionEvaluationFailureReason", "NormalOneDidNotWinTrick", 13)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardLostTrick", 14)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardsDidNotWinAllRequiredTricks", 15)]
        [TestCase("MissionEvaluationFailureReason", "NormalNineWonTrick", 16)]
        [TestCase("MissionEvaluationFailureReason", "InsufficientNormalOneWinningTricks", 17)]
        [TestCase("MissionEvaluationFailureReason", "WonTrickDifferenceExceeded", 18)]
        [TestCase("MissionEvaluationFailureReason", "SingleTrickWinnerUnassigned", 19)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantWonWithSpecialCard", 20)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantWonMultipleTricks", 21)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantDidNotWinExactlyOneTrick", 22)]
        [TestCase("MissionEvaluationFailureReason", "CaptainDidNotWinFirstTrick", 23)]
        [TestCase("MissionEvaluationFailureReason", "CaptainDidNotWinLastTrick", 24)]
        [TestCase("MissionEvaluationFailureReason", "FirstAndLastWinnerUnassigned", 25)]
        [TestCase("MissionEvaluationFailureReason", "FirstTrickWonByWrongParticipant", 26)]
        [TestCase("MissionEvaluationFailureReason", "FirstTrickWonWithSpecialCard", 27)]
        [TestCase("MissionEvaluationFailureReason", "IntermediateTrickWonBySelectedParticipant", 28)]
        [TestCase("MissionEvaluationFailureReason", "LastTrickWonByWrongParticipant", 29)]
        [TestCase("MissionEvaluationFailureReason", "LastTrickWonWithSpecialCard", 30)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardWinningOrderViolated", 31)]
        [TestCase("MissionEvaluationFailureReason", "HeartNineOwnerUnidentified", 32)]
        [TestCase("MissionEvaluationFailureReason", "HeartCapturedByWrongParticipant", 33)]
        [TestCase("MissionEvaluationFailureReason", "HeartCardsNotAllCaptured", 34)]
        [TestCase("MissionEvaluationFailureReason", "TrickDistributionUnassigned", 35)]
        [TestCase("MissionEvaluationFailureReason", "InitialTricksWonByWrongParticipant", 36)]
        [TestCase("MissionEvaluationFailureReason", "InitialTrickWinnerWonExtra", 37)]
        [TestCase("MissionEvaluationFailureReason", "FinalTrickWinnerWonEarly", 38)]
        [TestCase("MissionEvaluationFailureReason", "FinalTrickWonByWrongParticipant", 39)]
        [TestCase("MissionEvaluationFailureReason", "RemainingParticipantWonNoTrick", 40)]
        public void Serialize_EvaluationEnum_PreservesXmlIdentity(string typeName, string memberName,
            int publishedValue)
        {
            Type type = typeof(Contract.MissionEvaluationSnapshot).Assembly
                .GetType("Services.DataContracts." + typeName, true);
            object value = Enum.Parse(type, memberName);
            var serializer = new DataContractSerializer(type);
            string xml;
            using (var text = new StringWriter())
            {
                using (XmlWriter writer = XmlWriter.Create(text))
                {
                    serializer.WriteObject(writer, value);
                }
                xml = text.ToString();
            }

            XDocument document = XDocument.Parse(xml);

            Assert.That(document.Root.Name, Is.EqualTo(XName.Get(typeName, GameplayNamespace)));
        }

        [TestCase("MissionObjectiveStatus", "Pending", 0)]
        [TestCase("MissionObjectiveStatus", "Completed", 1)]
        [TestCase("MissionObjectiveStatus", "Failed", 2)]
        [TestCase("MissionAttemptEvaluationStatus", "NotEvaluated", 0)]
        [TestCase("MissionAttemptEvaluationStatus", "InProgress", 1)]
        [TestCase("MissionAttemptEvaluationStatus", "Succeeded", 2)]
        [TestCase("MissionAttemptEvaluationStatus", "Failed", 3)]
        [TestCase("MissionEvaluationFailureReason", "None", 0)]
        [TestCase("MissionEvaluationFailureReason", "ObjectiveCapturedByWrongSeat", 1)]
        [TestCase("MissionEvaluationFailureReason", "MultipleOrderedTokensInSameTrick", 2)]
        [TestCase("MissionEvaluationFailureReason", "MultipleArrowTokensInSameTrick", 3)]
        [TestCase("MissionEvaluationFailureReason", "OmegaSimultaneousCompletion", 4)]
        [TestCase("MissionEvaluationFailureReason", "PrecedingOrderTokenNotCompleted", 5)]
        [TestCase("MissionEvaluationFailureReason", "PrecedingArrowTokenNotCompleted", 6)]
        [TestCase("MissionEvaluationFailureReason", "OmegaObjectiveNotCompletedLast", 7)]
        [TestCase("MissionEvaluationFailureReason", "ObjectivesIncompleteAtMissionEnd", 8)]
        [TestCase("MissionEvaluationFailureReason", "Mission48OmegaNotInLastTrick", 9)]
        [TestCase("MissionEvaluationFailureReason", "Mission48PendingNonOmegaBeforeLastTrick", 10)]
        [TestCase("MissionEvaluationFailureReason", "SpecialMissionConstraint", 11)]
        [TestCase("MissionEvaluationFailureReason", "AllParticipantsWonAtLeastOneTrick", 12)]
        [TestCase("MissionEvaluationFailureReason", "NormalOneDidNotWinTrick", 13)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardLostTrick", 14)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardsDidNotWinAllRequiredTricks", 15)]
        [TestCase("MissionEvaluationFailureReason", "NormalNineWonTrick", 16)]
        [TestCase("MissionEvaluationFailureReason", "InsufficientNormalOneWinningTricks", 17)]
        [TestCase("MissionEvaluationFailureReason", "WonTrickDifferenceExceeded", 18)]
        [TestCase("MissionEvaluationFailureReason", "SingleTrickWinnerUnassigned", 19)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantWonWithSpecialCard", 20)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantWonMultipleTricks", 21)]
        [TestCase("MissionEvaluationFailureReason", "SelectedParticipantDidNotWinExactlyOneTrick", 22)]
        [TestCase("MissionEvaluationFailureReason", "CaptainDidNotWinFirstTrick", 23)]
        [TestCase("MissionEvaluationFailureReason", "CaptainDidNotWinLastTrick", 24)]
        [TestCase("MissionEvaluationFailureReason", "FirstAndLastWinnerUnassigned", 25)]
        [TestCase("MissionEvaluationFailureReason", "FirstTrickWonByWrongParticipant", 26)]
        [TestCase("MissionEvaluationFailureReason", "FirstTrickWonWithSpecialCard", 27)]
        [TestCase("MissionEvaluationFailureReason", "IntermediateTrickWonBySelectedParticipant", 28)]
        [TestCase("MissionEvaluationFailureReason", "LastTrickWonByWrongParticipant", 29)]
        [TestCase("MissionEvaluationFailureReason", "LastTrickWonWithSpecialCard", 30)]
        [TestCase("MissionEvaluationFailureReason", "SpecialCardWinningOrderViolated", 31)]
        [TestCase("MissionEvaluationFailureReason", "HeartNineOwnerUnidentified", 32)]
        [TestCase("MissionEvaluationFailureReason", "HeartCapturedByWrongParticipant", 33)]
        [TestCase("MissionEvaluationFailureReason", "HeartCardsNotAllCaptured", 34)]
        [TestCase("MissionEvaluationFailureReason", "TrickDistributionUnassigned", 35)]
        [TestCase("MissionEvaluationFailureReason", "InitialTricksWonByWrongParticipant", 36)]
        [TestCase("MissionEvaluationFailureReason", "InitialTrickWinnerWonExtra", 37)]
        [TestCase("MissionEvaluationFailureReason", "FinalTrickWinnerWonEarly", 38)]
        [TestCase("MissionEvaluationFailureReason", "FinalTrickWonByWrongParticipant", 39)]
        [TestCase("MissionEvaluationFailureReason", "RemainingParticipantWonNoTrick", 40)]
        public void Serialize_EvaluationEnum_PreservesMemberName(string typeName, string memberName, int publishedValue)
        {
            Type type = typeof(Contract.MissionEvaluationSnapshot).Assembly
                .GetType("Services.DataContracts." + typeName, true);
            object value = Enum.Parse(type, memberName);
            var serializer = new DataContractSerializer(type);
            string xml;
            using (var text = new StringWriter())
            {
                using (XmlWriter writer = XmlWriter.Create(text))
                {
                    serializer.WriteObject(writer, value);
                }
                xml = text.ToString();
            }

            XDocument document = XDocument.Parse(xml);

            Assert.That(document.Root.Value, Is.EqualTo(memberName));
        }

        public static IEnumerable<AppModels.MissionEvaluationFailureReason> FailureReasons()
        {
            return Enum.GetValues(typeof(AppModels.MissionEvaluationFailureReason)).Cast<AppModels
                .MissionEvaluationFailureReason>();
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesAttemptId(AppModels.MissionEvaluationFailureReason reason)
        {
            var snapshot = new AppModels.PlayerMatchSnapshot
            {
                MissionEvaluation = new AppModels.MissionEvaluationSnapshot
                {
                    MissionAttemptId = 7,
                    LastEvaluatedTrickNumber = 3,
                    MissionAttemptStatus = AppModels.MissionAttemptEvaluationStatus.Failed,
                    MissionFailureReason = reason
                }
            };

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.MissionAttemptId, Is.EqualTo(7));
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesTrickNumber(AppModels.MissionEvaluationFailureReason reason)
        {
            var snapshot = new AppModels.PlayerMatchSnapshot
            {
                MissionEvaluation = new AppModels.MissionEvaluationSnapshot
                {
                    MissionAttemptId = 7,
                    LastEvaluatedTrickNumber = 3,
                    MissionAttemptStatus = AppModels.MissionAttemptEvaluationStatus.Failed,
                    MissionFailureReason = reason
                }
            };

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.LastEvaluatedTrickNumber, Is.EqualTo(3));
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesAttemptStatus(AppModels.MissionEvaluationFailureReason reason)
        {
            var snapshot = new AppModels.PlayerMatchSnapshot
            {
                MissionEvaluation = new AppModels.MissionEvaluationSnapshot
                {
                    MissionAttemptId = 7,
                    LastEvaluatedTrickNumber = 3,
                    MissionAttemptStatus = AppModels.MissionAttemptEvaluationStatus.Failed,
                    MissionFailureReason = reason
                }
            };

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.MissionAttemptStatus,
                Is.EqualTo(Contract.MissionAttemptEvaluationStatus.Failed));
        }

        [TestCaseSource(nameof(FailureReasons))]
        public void MapSnapshot_Evaluation_PreservesFailureReason(AppModels.MissionEvaluationFailureReason reason)
        {
            var snapshot = new AppModels.PlayerMatchSnapshot
            {
                MissionEvaluation = new AppModels.MissionEvaluationSnapshot
                {
                    MissionAttemptId = 7,
                    LastEvaluatedTrickNumber = 3,
                    MissionAttemptStatus = AppModels.MissionAttemptEvaluationStatus.Failed,
                    MissionFailureReason = reason
                }
            };

            Contract.PlayerMatchSnapshot mapped = MapSnapshot(snapshot);

            Assert.That(mapped.MissionEvaluation.MissionFailureReason.ToString(), Is.EqualTo(reason.ToString()));
        }

        [Test]
        public void MapSnapshot_NoEvaluation_PreservesAbsence()
        {

            Assert.That(MapSnapshot(new AppModels.PlayerMatchSnapshot()).MissionEvaluation, Is.Null);
        }

        private static Contract.PlayerMatchSnapshot MapSnapshot(AppModels.PlayerMatchSnapshot snapshot)
        {
            Type mapper = typeof(global::Services.Services.LobbyService).Assembly
                .GetType("Services.Mapping.MatchGameplayMapper", true);
            return (Contract.PlayerMatchSnapshot)mapper.GetMethod("MapSnapshot",
                BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { snapshot });
        }

        private static Type GetMapper(bool isContractBoundary)
        {
            Assembly assembly = isContractBoundary ? typeof(global::Services.Services.LobbyService)
                .Assembly : typeof(global::Application.UseCases.MatchUseCase).Assembly;
            string typeName = isContractBoundary
            ? "Services.Mapping.MissionEvaluationContractMapper" : "Application.UseCases.MissionEvaluationMapper";
            return assembly.GetType(typeName, true);
        }
    }
}
