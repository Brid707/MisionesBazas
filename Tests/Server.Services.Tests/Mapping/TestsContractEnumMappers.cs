using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Services.Mapping;
using AppFriendship = Application.Models.Friendship;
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

        private static IEnumerable<AppModels.AccountCredentialStatus> AccountCredentialStatuses =>
            GetValues<AppModels.AccountCredentialStatus>();

        private static IEnumerable<AppModels.LobbyFailureReason> LobbyFailureReasons =>
            GetValues<AppModels.LobbyFailureReason>();

        private static IEnumerable<AppFriendship.FriendshipFailureReason> FriendshipFailureReasons =>
            GetValues<AppFriendship.FriendshipFailureReason>();

        private static IEnumerable<AppModels.AccountOperationFailureReason> AccountOperationFailureReasons =>
            GetValues<AppModels.AccountOperationFailureReason>();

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

        [TestCaseSource(nameof(AccountCredentialStatuses))]
        public void MapAccountCredentialStatus_DefinedValue_KeepsName(AppModels.AccountCredentialStatus status)
        {
            Assert.That(AccountCredentialStatusMapper.MapStatus(status).ToString(), Is.EqualTo(status.ToString()));
        }

        [Test]
        public void MapAccountCredentialStatus_UndefinedValue_ThrowsArgumentOutOfRangeException()
        {
            Assert.That(() => AccountCredentialStatusMapper.MapStatus(
                (AppModels.AccountCredentialStatus)UndefinedEnumValue),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(LobbyFailureReasons))]
        public void MapLobbyFailureReason_DefinedValue_KeepsName(AppModels.LobbyFailureReason reason)
        {
            Assert.That(LobbyFailureReasonMapper.MapFailureReason(reason).ToString(), Is.EqualTo(reason.ToString()));
        }

        [Test]
        public void MapLobbyFailureReason_UndefinedValue_ThrowsArgumentOutOfRangeException()
        {
            Assert.That(() => LobbyFailureReasonMapper.MapFailureReason(
                (AppModels.LobbyFailureReason)UndefinedEnumValue),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(FriendshipFailureReasons))]
        public void MapFriendshipFailureReason_DefinedValue_KeepsName(AppFriendship.FriendshipFailureReason reason)
        {
            Assert.That(FriendshipFailureReasonMapper.MapFailureReason(reason).ToString(),
                Is.EqualTo(reason.ToString()));
        }

        [Test]
        public void MapFriendshipFailureReason_UndefinedValue_ThrowsArgumentOutOfRangeException()
        {
            Assert.That(() => FriendshipFailureReasonMapper.MapFailureReason(
                (AppFriendship.FriendshipFailureReason)UndefinedEnumValue),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCaseSource(nameof(AccountOperationFailureReasons))]
        public void MapAccountOperationFailureReason_DefinedValue_KeepsName(
            AppModels.AccountOperationFailureReason reason)
        {
            Assert.That(AccountOperationFailureReasonMapper.MapFailureReason(reason).ToString(),
                Is.EqualTo(reason.ToString()));
        }

        [Test]
        public void MapAccountOperationFailureReason_UndefinedValue_ThrowsArgumentOutOfRangeException()
        {
            Assert.That(() => AccountOperationFailureReasonMapper.MapFailureReason(
                (AppModels.AccountOperationFailureReason)UndefinedEnumValue),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static IEnumerable<TEnum> GetValues<TEnum>()
        {
            return Enum.GetValues(typeof(TEnum)).Cast<TEnum>();
        }
    }
}
