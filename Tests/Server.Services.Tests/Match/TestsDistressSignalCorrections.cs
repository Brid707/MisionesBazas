using System;
using System.ServiceModel;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Services;
using TestSupport;

using Contract = global::Services.DataContracts;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsDistressSignalCorrections
    {
        private const int ParticipantUserId = 7;
        private const string LobbyCode = "ROOM1";
        private const long CommittedStateVersion = 12;
        private ILobbyUseCase _lobby;
        private IMatchUseCase _match;
        private int _accessCheckCount;
        private int _accessCheckCountAtGameplay;
        private int _publishedCount;
        private string _checkedLobbyCode;
        private int _checkedParticipantUserId;
        private string _publishedLobbyCode;
        private long _publishedVersion;
        [SetUp]
        public void SetUp()
        {
            _lobby = Substitute.For<ILobbyUseCase>();
            _match = Substitute.For<IMatchUseCase>();
            _lobby.Match.Returns(_match);
            _accessCheckCount = 0;
            _accessCheckCountAtGameplay = 0;
            _publishedCount = 0;
            _checkedLobbyCode = null;
            _publishedLobbyCode = null;
            _checkedParticipantUserId = 0;
            _publishedVersion = 0;
            _match.SubmitDistressSignal(Arg.Any<DistressSignalRequest>(), ParticipantUserId).Returns(_ =>
            {
                _accessCheckCountAtGameplay = _accessCheckCount;
                return new DistressSignalCommit

                {
                    HasStateChanged = true,
                    IsExecuted = true,
                    CommittedMatchStateVersion = CommittedStateVersion
                };
            });
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_ChecksAccessBeforeGameplay()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_accessCheckCountAtGameplay, Is.EqualTo(1));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_PublishesCorrectLobby()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_publishedLobbyCode, Is.EqualTo(LobbyCode));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_PublishesCommittedVersion()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_publishedVersion, Is.EqualTo(CommittedStateVersion));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_ChecksCorrectLobby()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_checkedLobbyCode, Is.EqualTo(LobbyCode));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_ChecksAuthenticatedParticipant()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_checkedParticipantUserId, Is.EqualTo(ParticipantUserId));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_ReturnsExecutedConfirmation()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(confirmation.IsExecuted, Is.True);
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_ReturnsCommittedVersion()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(confirmation.CommittedMatchStateVersion, Is.EqualTo(CommittedStateVersion));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_ChecksAccessOnce()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_accessCheckCount, Is.EqualTo(1));
        }

        [Test]
        public void SubmitDistressSignal_AcceptedRequest_PublishesOnce()
        {
            LobbyDistressSignalService service = CreateService(false);

            Contract.DistressSignalConfirmation confirmation = service.SubmitDistressSignal(CreateSubmission(),
                ParticipantUserId);

            Assert.That(_publishedCount, Is.EqualTo(1));
        }

        [Test]
        public void SubmitDistressSignal_InvalidRequest_ReturnsTypedFault()
        {
            LobbyDistressSignalService service = CreateService(false);
            Contract.DistressSignalSubmission submission = CreateSubmission();
            submission.ActionType = Contract.DistressSignalActionType.None;

            FaultException<Contract.DistressSignalFault> failure = ExceptionCapture.Capture<FaultException<Contract
                .DistressSignalFault>>(() => service.SubmitDistressSignal(submission, ParticipantUserId));

            Assert.That(failure, Is.TypeOf<FaultException<Contract.DistressSignalFault>>());
        }

        [Test]
        public void SubmitDistressSignal_InvalidRequest_ReportsInvalidSubmission()
        {
            LobbyDistressSignalService service = CreateService(false);
            Contract.DistressSignalSubmission submission = CreateSubmission();
            submission.ActionType = Contract.DistressSignalActionType.None;

            FaultException<Contract.DistressSignalFault> failure = ExceptionCapture.Capture<FaultException<Contract
                .DistressSignalFault>>(() => service.SubmitDistressSignal(submission, ParticipantUserId));

            Assert.That(failure.Detail.FailureReason,
                Is.EqualTo(Contract.DistressSignalFailureReason.InvalidSubmission));
        }

        [Test]
        public void SubmitDistressSignal_InvalidRequest_DoesNotCheckAccess()
        {
            LobbyDistressSignalService service = CreateService(false);
            Contract.DistressSignalSubmission submission = CreateSubmission();
            submission.ActionType = Contract.DistressSignalActionType.None;

            FaultException<Contract.DistressSignalFault> failure = ExceptionCapture.Capture<FaultException<Contract
                .DistressSignalFault>>(() => service.SubmitDistressSignal(submission, ParticipantUserId));

            Assert.That(_accessCheckCount, Is.Zero);
        }

        [Test]
        public void SubmitDistressSignal_InvalidRequest_DoesNotProcessGameplay()
        {
            LobbyDistressSignalService service = CreateService(false);
            Contract.DistressSignalSubmission submission = CreateSubmission();
            submission.ActionType = Contract.DistressSignalActionType.None;

            FaultException<Contract.DistressSignalFault> failure = ExceptionCapture.Capture<FaultException<Contract
                .DistressSignalFault>>(() => service.SubmitDistressSignal(submission, ParticipantUserId));

            Assert.That(_match.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void SubmitDistressSignal_DeniedRequest_ReturnsAccessFault()
        {
            LobbyDistressSignalService service = CreateService(true);

            FaultException failure = ExceptionCapture.Capture<FaultException>(() => service
                .SubmitDistressSignal(CreateSubmission(), ParticipantUserId));

            Assert.That(failure, Is.TypeOf<FaultException>());
        }

        [Test]
        public void SubmitDistressSignal_DeniedRequest_DoesNotProcessGameplay()
        {
            LobbyDistressSignalService service = CreateService(true);

            FaultException failure = ExceptionCapture.Capture<FaultException>(() => service
                .SubmitDistressSignal(CreateSubmission(), ParticipantUserId));

            Assert.That(_match.ReceivedCalls(), Is.Empty);
        }

        private LobbyDistressSignalService CreateService(bool shouldDenyAccess)
        {
            return new LobbyDistressSignalService(_lobby, (lobbyCode, version) =>
            {
                _publishedLobbyCode = lobbyCode;
                _publishedVersion = version;
                _publishedCount++;
            }, (lobbyCode, participantUserId) =>
            {
                if (shouldDenyAccess)
                {
                    throw new FaultException("Denied fixture request");
                }

                _checkedLobbyCode = lobbyCode;
                _checkedParticipantUserId = participantUserId;
                _accessCheckCount++;
            });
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
