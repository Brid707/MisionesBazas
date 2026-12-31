using System;
using System.Collections.Generic;
using System.Linq;
using Model.Services;
using NUnit.Framework;
using BlindObjectiveResponseContract = Model.GameServices.BlindObjectiveResponse;
using DepartureResolutionFailureReasonContract = Model.GameServices.DepartureResolutionFailureReason;
using DistressPassDirectionContract = Model.GameServices.DistressPassDirection;
using DistressSignalActionTypeContract = Model.GameServices.DistressSignalActionType;
using DistressSignalFailureReasonContract = Model.GameServices.DistressSignalFailureReason;
using DistressSignalPhaseContract = Model.GameServices.DistressSignalPhase;
using MatchAccessFailureReasonContract = Model.GameServices.MatchAccessFailureReason;
using MatchDepartureOutcomeStatusContract = Model.GameServices.MatchDepartureOutcomeStatus;
using MatchDepartureVoteOptionContract = Model.GameServices.MatchDepartureVoteOption;
using MatchRejectionReasonContract = Model.GameServices.MatchRejectionReason;
using MissionAttemptEvaluationStatusContract = Model.GameServices.MissionAttemptEvaluationStatus;
using MissionEvaluationFailureReasonContract = Model.GameServices.MissionEvaluationFailureReason;
using MissionObjectiveDraftActionContract = Model.GameServices.MissionObjectiveDraftAction;
using MissionObjectiveDraftRejectionReasonContract = Model.GameServices.MissionObjectiveDraftRejectionReason;
using MissionObjectiveStatusContract = Model.GameServices.MissionObjectiveStatus;
using MissionObjectiveTokenContract = Model.GameServices.MissionObjectiveToken;
using MissionPreparationFailureReasonContract = Model.GameServices.MissionPreparationFailureReason;
using MissionPreparationStageContract = Model.GameServices.MissionPreparationStage;
using MissionRetryRejectionReasonContract = Model.GameServices.MissionRetryRejectionReason;
using MissionTransitionKindContract = Model.GameServices.MissionTransitionKind;
using MissionTransitionStatusContract = Model.GameServices.MissionTransitionStatus;
using RadioCommunicationFailureReasonContract = Model.GameServices.RadioCommunicationFailureReason;
using RadioCommunicationMarkerContract = Model.GameServices.RadioCommunicationMarker;
using RadioCommunicationModeContract = Model.GameServices.RadioCommunicationMode;

namespace Client.Model.Tests.Match
{
    [TestFixture(typeof(BlindObjectiveResponseContract), typeof(BlindObjectiveResponse))]
    [TestFixture(typeof(DepartureResolutionFailureReasonContract), typeof(DepartureResolutionFailureReason))]
    [TestFixture(typeof(DistressPassDirectionContract), typeof(DistressPassDirection))]
    [TestFixture(typeof(DistressSignalFailureReasonContract), typeof(DistressSignalFailureReason))]
    [TestFixture(typeof(DistressSignalPhaseContract), typeof(DistressSignalPhase))]
    [TestFixture(typeof(MatchAccessFailureReasonContract), typeof(MatchAccessFailureReason))]
    [TestFixture(typeof(MatchDepartureOutcomeStatusContract), typeof(MatchDepartureOutcomeStatus))]
    [TestFixture(typeof(MatchRejectionReasonContract), typeof(MatchRejectionReason))]
    [TestFixture(typeof(MissionAttemptEvaluationStatusContract), typeof(MissionAttemptEvaluationStatus))]
    [TestFixture(typeof(MissionEvaluationFailureReasonContract), typeof(MissionEvaluationFailureReason))]
    [TestFixture(typeof(MissionObjectiveDraftRejectionReasonContract), typeof(MissionObjectiveDraftRejectionReason))]
    [TestFixture(typeof(MissionObjectiveStatusContract), typeof(MissionObjectiveStatus))]
    [TestFixture(typeof(MissionObjectiveTokenContract), typeof(MissionObjectiveToken))]
    [TestFixture(typeof(MissionPreparationFailureReasonContract), typeof(MissionPreparationFailureReason))]
    [TestFixture(typeof(MissionPreparationStageContract), typeof(MissionPreparationStage))]
    [TestFixture(typeof(MissionRetryRejectionReasonContract), typeof(MissionRetryRejectionReason))]
    [TestFixture(typeof(MissionTransitionKindContract), typeof(MissionTransitionKind))]
    [TestFixture(typeof(MissionTransitionStatusContract), typeof(MissionTransitionStatus))]
    [TestFixture(typeof(RadioCommunicationFailureReasonContract), typeof(RadioCommunicationFailureReason))]
    [TestFixture(typeof(RadioCommunicationMarkerContract), typeof(RadioCommunicationMarker))]
    [TestFixture(typeof(RadioCommunicationModeContract), typeof(RadioCommunicationMode))]
    [TestFixture(typeof(BlindObjectiveResponse), typeof(BlindObjectiveResponseContract))]
    [TestFixture(typeof(DistressPassDirection), typeof(DistressPassDirectionContract))]
    [TestFixture(typeof(DistressSignalActionType), typeof(DistressSignalActionTypeContract))]
    [TestFixture(typeof(MatchDepartureVoteOption), typeof(MatchDepartureVoteOptionContract))]
    [TestFixture(typeof(MissionObjectiveDraftAction), typeof(MissionObjectiveDraftActionContract))]
    [TestFixture(typeof(RadioCommunicationMarker), typeof(RadioCommunicationMarkerContract))]
    public sealed class TestsContractEnumMapper<TSource, TTarget>
        where TSource : struct, Enum
        where TTarget : struct, Enum
    {
        private const int UnknownValue = int.MaxValue;

        [Test]
        public void Map_EverySourceMember_FindsMemberWithSameName()
        {
            TSource[] sourceValues = (TSource[])Enum.GetValues(typeof(TSource));

            IEnumerable<string> mappedNames = sourceValues.Select(MapToTargetName).ToArray();

            Assert.That(mappedNames, Is.EqualTo(Enum.GetNames(typeof(TSource))));
        }

        [Test]
        public void Map_UnknownSourceMember_ReturnsFallback()
        {
            TTarget fallbackValue = ((TTarget[])Enum.GetValues(typeof(TTarget))).Last();
            TSource unknownValue = (TSource)Enum.ToObject(typeof(TSource), UnknownValue);

            TTarget mappedValue = ContractEnumMapper.Map(unknownValue, fallbackValue);

            Assert.That(mappedValue, Is.EqualTo(fallbackValue));
        }

        private static string MapToTargetName(TSource sourceValue)
        {
            return ContractEnumMapper.Map(sourceValue, default(TTarget)).ToString();
        }
    }
}
