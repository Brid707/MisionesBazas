using System;
using System.Collections.Generic;
using System.Globalization;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using Contract = Services.DataContracts;
using Resources = View.Properties.Langs.Resources;

namespace Server.Application.Tests.Match
{
    [TestFixture]
    public sealed class TestsDistressSignalCorrections
    {
        private const int ParticipantUserId = 7;
        private const string LobbyCode = "ROOM1";
        private const string DistressFailurePrefix = "Distress_Error_";
        private const long CommittedStateVersion = 12;

        public static IEnumerable<TestCaseData> LocalizedFailureCases()
        {
            foreach (Contract.DistressSignalFailureReason failure in
                Enum.GetValues(typeof(Contract.DistressSignalFailureReason)))
            {
                if (failure != Contract.DistressSignalFailureReason.None)
                {
                    foreach (string languageCode in new[] { "es-MX", "en-US" })
                    {
                        yield return new TestCaseData(failure, languageCode);
                    }
                }
            }
        }

        [TestCaseSource(nameof(LocalizedFailureCases))]
        public void DistressRejection_HasExplicitTranslation(Contract.DistressSignalFailureReason failure,
            string languageCode)
        {
            string resourceKey = DistressFailurePrefix + failure;
            var culture = CultureInfo.GetCultureInfo(languageCode);
            var resources = Resources.ResourceManager.GetResourceSet(culture, true, false);
            Assert.That(resources, Is.Not.Null);
            Assert.That(resources.GetString(resourceKey), Is.Not.Null.And.Not.Empty);
            Assert.That(Resources.ResourceManager.GetString(resourceKey, culture),
                Is.EqualTo(resources.GetString(resourceKey)));
        }

        [Test]
        public void AcceptedRequest_ChecksAccessBeforeProcessingAndPublishesCommittedVersion()
        {
            ILobbyUseCase lobby = Substitute.For<ILobbyUseCase>();
            IMatchUseCase match = Substitute.For<IMatchUseCase>();
            lobby.Match.Returns(match);
            int accessCheckCount = 0;
            int publishedCount = 0;
            match.SubmitDistressSignal(Arg.Any<DistressSignalRequest>(), ParticipantUserId).Returns(call =>
            {
                Assert.That(accessCheckCount, Is.EqualTo(1));
                return new DistressSignalCommit
                {
                    HasStateChanged = true,
                    IsExecuted = true,
                    CommittedMatchStateVersion = CommittedStateVersion
                };
            });
            var service = new LobbyDistressSignalService(lobby, (lobbyCode, stateVersion) =>
            {
                Assert.That(lobbyCode, Is.EqualTo(LobbyCode));
                Assert.That(stateVersion, Is.EqualTo(CommittedStateVersion));
                publishedCount++;
            }, (lobbyCode, participantUserId) =>
            {
                Assert.That(lobbyCode, Is.EqualTo(LobbyCode));
                Assert.That(participantUserId, Is.EqualTo(ParticipantUserId));
                accessCheckCount++;
            });

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(
                CreateSubmission(), ParticipantUserId);

            Assert.That(confirmation.IsExecuted, Is.True);
            Assert.That(confirmation.CommittedMatchStateVersion, Is.EqualTo(CommittedStateVersion));
            Assert.That(accessCheckCount, Is.EqualTo(1));
            Assert.That(publishedCount, Is.EqualTo(1));
        }

        [Test]
        public void InvalidRequest_IsRejectedBeforeAccessChecksOrGameplay()
        {
            ILobbyUseCase lobby = Substitute.For<ILobbyUseCase>();
            IMatchUseCase match = Substitute.For<IMatchUseCase>();
            lobby.Match.Returns(match);
            bool wasAccessChecked = false;
            var service = new LobbyDistressSignalService(lobby, (lobbyCode, version) => { },
                (lobbyCode, participantUserId) => wasAccessChecked = true);
            Contract.DistressSignalSubmission submission = CreateSubmission();
            submission.ActionType = Contract.DistressSignalActionType.None;

            var fault = Assert.Throws<FaultException<Contract.DistressSignalFault>>(() =>
                service.SubmitDistressSignal(submission, ParticipantUserId));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(Contract.DistressSignalFailureReason.InvalidSubmission));
            Assert.That(wasAccessChecked, Is.False);
            match.DidNotReceive().SubmitDistressSignal(Arg.Any<DistressSignalRequest>(), Arg.Any<int>());
        }

        [Test]
        public void DeniedRequest_DoesNotProcessGameplay()
        {
            ILobbyUseCase lobby = Substitute.For<ILobbyUseCase>();
            IMatchUseCase match = Substitute.For<IMatchUseCase>();
            lobby.Match.Returns(match);
            var service = new LobbyDistressSignalService(lobby, (lobbyCode, version) => { },
                (lobbyCode, participantUserId) => { throw new FaultException("Denied fixture request"); });

            Assert.Throws<FaultException>(() => service.SubmitDistressSignal(CreateSubmission(), ParticipantUserId));

            match.DidNotReceive().SubmitDistressSignal(Arg.Any<DistressSignalRequest>(), Arg.Any<int>());
        }

        private static Contract.DistressSignalSubmission CreateSubmission()
        {
            return new Contract.DistressSignalSubmission
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionAttemptId = 1,
                ActionType = Contract.DistressSignalActionType.ProposeUsage,
                SelectedDirection = Contract.DistressPassDirection.None,
                IsVoteAccepted = true
            };
        }
    }
}
