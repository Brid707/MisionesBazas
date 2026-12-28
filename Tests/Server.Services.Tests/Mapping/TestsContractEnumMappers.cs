using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Services.Mapping;
using AppModels = Application.Models;

namespace Server.Services.Tests.Mapping
{
    [TestFixture]
    public sealed class TestsContractEnumMappers
    {
        private const int UndefinedEnumValue = -1;

        private static IEnumerable<AppModels.MatchRejectionReason> MatchRejectionReasons =>
            GetValues<AppModels.MatchRejectionReason>();

        private static IEnumerable<AppModels.MissionObjectiveToken> MissionObjectiveTokens =>
            GetValues<AppModels.MissionObjectiveToken>();

        private static IEnumerable<AppModels.RadioCommunicationFailureReason> RadioFailureReasons =>
            GetValues<AppModels.RadioCommunicationFailureReason>();

        private static IEnumerable<AppModels.MissionEvaluationFailureReason> EvaluationFailureReasons =>
            GetValues<AppModels.MissionEvaluationFailureReason>();

        [TestCaseSource(nameof(MatchRejectionReasons))]
        public void MapMatchRejectionReason_DefinedValue_KeepsName(AppModels.MatchRejectionReason reason)
        {
            Assert.That(MatchGameplayContractEnumMapper.MapMatchRejectionReason(reason).ToString(),
                Is.EqualTo(reason.ToString()));
        }

        [TestCaseSource(nameof(MissionObjectiveTokens))]
        public void MapMissionObjectiveToken_DefinedValue_KeepsName(AppModels.MissionObjectiveToken token)
        {
            Assert.That(MatchGameplayContractEnumMapper.MapMissionObjectiveToken(token).ToString(),
                Is.EqualTo(token.ToString()));
        }

        [TestCaseSource(nameof(RadioFailureReasons))]
        public void MapRadioCommunicationFailureReason_DefinedValue_KeepsName(
            AppModels.RadioCommunicationFailureReason reason)
        {
            Assert.That(MatchGameplayContractEnumMapper.MapRadioCommunicationFailureReason(reason).ToString(),
                Is.EqualTo(reason.ToString()));
        }

        [TestCaseSource(nameof(EvaluationFailureReasons))]
        public void MapFailureReason_DefinedValue_KeepsName(AppModels.MissionEvaluationFailureReason reason)
        {
            Assert.That(MissionEvaluationContractMapper.MapFailureReason(reason).ToString(),
                Is.EqualTo(reason.ToString()));
        }

        [Test]
        public void MapFailureReason_UndefinedValue_ThrowsArgumentOutOfRangeException()
        {
            Assert.That(() => MissionEvaluationContractMapper.MapFailureReason(
                (AppModels.MissionEvaluationFailureReason)UndefinedEnumValue),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static IEnumerable<TEnum> GetValues<TEnum>()
        {
            return Enum.GetValues(typeof(TEnum)).Cast<TEnum>();
        }
    }
}
