using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Server.Application.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchRetryAndTransitionHandlers
    {
        private const string LobbyCode = "TRN08";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string DealFailureMessage = "Deck deal failure";

        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int DefaultTargetMissions = 5;
        private const int FirstSeat = 0;
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourthUserId = 104;
        private const int OutsiderUserId = 999;

        private const int SecondArgIndex = 1;
        private const int ThreePlayerTotalTricks = 13;
        private const int FourPlayerTotalTricks = 10;
        private const int ZeroCount = 0;
        private const int SinglePreparationLimit = 1;
        private const int NextMissionNumber = 2;
        private const int SecondAttemptNumber = 2;

        private const long InitialTimestampMilliseconds = 1000;
        private const long ZeroVersion = 0;
        private const long ZeroDeadline = 0;
        private const long InitialConnectionVersion = 1;
        private const long UpdatedConnectionVersion = 2;

        private const int DiamondOneCardId = 1;
        private const int DiamondFiveCardId = 5;
        private const int DiamondNineCardId = 9;
        private const int ClubTwoCardId = 11;
        private const int ClubEightCardId = 17;
        private const int HeartFourCardId = 22;
        private const int SpadeThreeCardId = 30;
        private const int SpadeSevenCardId = 34;

        private MatchState _matchState;
        private IMatchClock _matchClock;
        private IMatchParticipantPresence _participantPresence;
        private IMissionDeckDealer _deckDealer;
        private SequentialIdentifierGenerator _identifierGenerator;
        private MatchUseCase _matchUseCase;
        private long _currentTimestampMilliseconds;

        [Test]
        public void ConfirmMissionRetry_NullRequest_ReturnsRetryUnavailableWithZeroVersion()
        {
            StartControlledMatch();

            MissionRetryConfirmation confirmation = _matchUseCase.ConfirmMissionRetry(null, FirstUserId);

            Assert.That(confirmation.RejectionReason == MissionRetryRejectionReason.RetryUnavailable &&
                confirmation.CommittedMatchStateVersion == ZeroVersion, Is.True);
        }

        [Test]
        public void ConfirmMissionRetry_UnknownLobbyCode_ReturnsRetryUnavailableWithZeroVersion()
        {
            StartControlledMatch();
            MissionRetryRequest request = CreateRetryRequest() with { LobbyCode = UnknownLobbyCode };

            MissionRetryConfirmation confirmation = _matchUseCase.ConfirmMissionRetry(request, FirstUserId);

            Assert.That(confirmation.RejectionReason == MissionRetryRejectionReason.RetryUnavailable &&
                confirmation.CommittedMatchStateVersion == ZeroVersion, Is.True);
        }

        [Test]
        public void ConfirmMissionRetry_OutsiderParticipant_ReturnsRetryUnavailableWithZeroVersion()
        {
            StartControlledMatch();
            MissionRetryRequest request = CreateRetryRequest();

            MissionRetryConfirmation confirmation = _matchUseCase.ConfirmMissionRetry(request, OutsiderUserId);

            Assert.That(confirmation.RejectionReason == MissionRetryRejectionReason.RetryUnavailable &&
                confirmation.CommittedMatchStateVersion == ZeroVersion, Is.True);
        }

        [Test]
        public void ConfirmMissionRetry_ValidParticipant_ReturnsRetryUnavailableWithCurrentAttemptId()
        {
            StartControlledMatch();
            MissionRetryRequest request = CreateRetryRequest();

            MissionRetryConfirmation confirmation = _matchUseCase.ConfirmMissionRetry(request, FirstUserId);

            Assert.That(confirmation.RejectionReason == MissionRetryRejectionReason.RetryUnavailable &&
                confirmation.CurrentMissionAttemptId == _matchState.MissionAttempt.MissionAttemptId, Is.True);
        }

        [Test]
        public void ConfirmMissionRetry_ValidParticipant_ReturnsCommittedMatchStateVersion()
        {
            StartControlledMatch();
            MissionRetryRequest request = CreateRetryRequest();

            MissionRetryConfirmation confirmation = _matchUseCase.ConfirmMissionRetry(request, FirstUserId);

            Assert.That(confirmation.CommittedMatchStateVersion, Is.EqualTo(_matchState.MatchStateVersion));
        }

        [Test]
        public void TakeDueMissionTransitions_InProgressMatch_ReturnsEmptyAndStaysInactive()
        {
            StartControlledMatch();

            IReadOnlyList<MissionTransitionWork> dueTransitions =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(dueTransitions.Count == ZeroCount &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.Inactive, Is.True);
        }

        [Test]
        public void TakeDueMissionTransitions_ActiveDepartureVote_SkipsScheduling()
        {
            StartControlledMatch(participantUserIds: new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            FinishCurrentMission(MissionAttemptStatus.Failed);
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            IReadOnlyList<MissionTransitionWork> dueTransitions =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(dueTransitions.Count == ZeroCount &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.Inactive, Is.True);
        }

        [Test]
        public void TakeDueMissionTransitions_SucceededFinalMission_MarksCampaignCompleted()
        {
            StartControlledMatch(targetMissionCount: MissionCatalog.MinimumMissionNumber);
            FinishCurrentMission(MissionAttemptStatus.Succeeded);

            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(_matchState.MissionTransitionStatus,
                Is.EqualTo(MissionTransitionScheduleStatus.CampaignCompleted));
        }

        [Test]
        public void TakeDueMissionTransitions_MissingParticipants_MarksWaitingForParticipants()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Failed);
            ConfigurePresence(InitialConnectionVersion, new[] { ThirdUserId });

            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(_matchState.MissionTransitionStatus,
                Is.EqualTo(MissionTransitionScheduleStatus.WaitingForParticipants));
        }

        [Test]
        public void TakeDueMissionTransitions_NewSchedule_AssignsGeneratedScheduleIdentifier()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Failed);

            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(_matchState.MissionTransitionScheduleId,
                Is.EqualTo(_identifierGenerator.GeneratedIdentifiers.Last()));
        }

        [Test]
        public void TakeDueMissionTransitions_RetryAtMaximumAttemptNumber_MarksAttemptLimitReached()
        {
            StartControlledMatch();
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Failed,
                AttemptNumber = int.MaxValue
            });

            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(_matchState.MissionTransitionStatus,
                Is.EqualTo(MissionTransitionScheduleStatus.AttemptLimitReached));
        }

        [Test]
        public void TakeDueMissionTransitions_AllConnectedBeforeDeadline_StartsCountingDownAndReturnsEmpty()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Failed);

            IReadOnlyList<MissionTransitionWork> dueTransitions =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(dueTransitions.Count == ZeroCount &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.CountingDown, Is.True);
        }

        [Test]
        public void TakeDueMissionTransitions_FailedMissionAtDeadline_ReservesRetryTransitionWork()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Failed);
            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            _currentTimestampMilliseconds += MissionTransitionPolicy.CountdownMilliseconds;

            IReadOnlyList<MissionTransitionWork> dueTransitions =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(dueTransitions.Count == SinglePreparationLimit &&
                dueTransitions[FirstSeat].TransitionAction == MissionTransitionAction.RetryCurrentMission, Is.True);
        }

        [Test]
        public void TakeDueMissionTransitions_SucceededMissionAtDeadline_ReservesAdvanceToNextMissionWork()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Succeeded);
            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            _currentTimestampMilliseconds += MissionTransitionPolicy.CountdownMilliseconds;

            IReadOnlyList<MissionTransitionWork> dueTransitions =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(dueTransitions.Count == SinglePreparationLimit &&
                dueTransitions[FirstSeat].TransitionAction == MissionTransitionAction.AdvanceToNextMission &&
                dueTransitions[FirstSeat].DestinationMissionNumber == NextMissionNumber, Is.True);
        }

        [Test]
        public void TakeDueMissionTransitions_ZeroMaximumPreparations_DoesNotReserveDueTransition()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Failed);
            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            _currentTimestampMilliseconds += MissionTransitionPolicy.CountdownMilliseconds;

            IReadOnlyList<MissionTransitionWork> dueTransitions = _matchUseCase.TakeDueMissionTransitions(ZeroCount);

            Assert.That(dueTransitions.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void TakeDueMissionTransitions_ConnectionVersionChanges_ResetsCountdownDeadline()
        {
            StartControlledMatch();
            FinishCurrentMission(MissionAttemptStatus.Failed);
            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            long initialDeadline = _matchState.MissionTransitionDeadlineMilliseconds;
            _currentTimestampMilliseconds += MissionTransitionPolicy.SchedulerIntervalMilliseconds;
            ConfigurePresence(UpdatedConnectionVersion, Array.Empty<int>());

            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);

            Assert.That(_matchState.MissionTransitionDeadlineMilliseconds, Is.GreaterThan(initialDeadline));
        }

        [Test]
        public void ExecuteScheduledMissionTransition_AdvanceToNextMission_CommitsNextMissionWithInitialAttempt()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Succeeded);

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(result.HasAppliedMissionTransition &&
                _matchState.MissionAttempt.MissionNumber == NextMissionNumber &&
                _matchState.MissionAttempt.AttemptNumber == MissionProgressionPolicy.InitialAttemptNumber, Is.True);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_RetryCurrentMission_CommitsSameMissionWithIncrementedAttempt()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(result.HasAppliedMissionTransition &&
                _matchState.MissionAttempt.MissionNumber == MissionCatalog.MinimumMissionNumber &&
                _matchState.MissionAttempt.AttemptNumber == SecondAttemptNumber, Is.True);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_UnknownLobbyCode_ReturnsUnchangedResult()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed) with
            {
                LobbyCode = UnknownLobbyCode
            };

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(result.HasStateChanged, Is.False);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_StaleScheduleId_ReturnsUnchangedResult()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed) with
            {
                MissionTransitionScheduleId = Guid.NewGuid()
            };

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(result.HasStateChanged, Is.False);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_CancelledToken_ReleasesBackToCountingDown()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            using CancellationTokenSource tokenSource = new CancellationTokenSource();
            tokenSource.Cancel();

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, tokenSource.Token);

            Assert.That(!result.HasAppliedMissionTransition &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.CountingDown, Is.True);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_PresenceNotConfirmed_ReleasesBackToCountingDown()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            _participantPresence.IsPresenceConfirmed(Arg.Any<MatchPresenceQuery>()).Returns(false);

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(!result.HasAppliedMissionTransition &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.CountingDown, Is.True);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_ConnectionVersionChangedBeforeCommit_ReleasesBackToCountingDown()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            ConfigurePresence(UpdatedConnectionVersion, Array.Empty<int>());

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(!result.HasAppliedMissionTransition &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.CountingDown, Is.True);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_MissingParticipantBeforeCommit_ReleasesToWaitingForParticipants()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            ConfigurePresence(InitialConnectionVersion, new[] { ThirdUserId });

            MissionTransitionExecutionResult result =
                _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(!result.HasAppliedMissionTransition &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.WaitingForParticipants, Is.True);
        }

        [Test]
        public void ExecuteScheduledMissionTransition_DeckDealerThrowsMatchDeckDealException_SetsPreparationFailed()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            _deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ =>
                throw new MatchDeckDealException(DealFailureMessage, new InvalidOperationException()));

            _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(_matchState.MissionTransitionStatus,
                Is.EqualTo(MissionTransitionScheduleStatus.PreparationFailed));
        }

        [Test]
        public void ExecuteScheduledMissionTransition_DeckDealerThrowsInvalidOperationException_SetsPreparationFailed()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            _deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => throw new InvalidOperationException());

            _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(_matchState.MissionTransitionStatus,
                Is.EqualTo(MissionTransitionScheduleStatus.PreparationFailed));
        }

        [Test]
        public void ExecuteScheduledMissionTransition_DeckDealerThrowsArgumentException_SetsPreparationFailed()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            _deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => throw new ArgumentException());

            _matchUseCase.ExecuteScheduledMissionTransition(work, CancellationToken.None);

            Assert.That(_matchState.MissionTransitionStatus,
                Is.EqualTo(MissionTransitionScheduleStatus.PreparationFailed));
        }

        [Test]
        public void ReleaseMissionTransitionReservation_PreparationFailedTrue_SetsPreparationFailedWithBackoff()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            long expectedDeadline = _currentTimestampMilliseconds +
                MissionTransitionPolicy.PreparationBackoffMilliseconds;

            MissionTransitionExecutionResult result = _matchUseCase.ReleaseMissionTransitionReservation(work, true);

            Assert.That(result.HasStateChanged &&
                _matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.PreparationFailed &&
                _matchState.MissionTransitionDeadlineMilliseconds == expectedDeadline, Is.True);
        }

        [Test]
        public void ReleaseMissionTransitionReservation_ParticipantsMissing_SetsWaitingForParticipantsWithZeroDeadline()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed);
            ConfigurePresence(InitialConnectionVersion, new[] { SecondUserId });

            _matchUseCase.ReleaseMissionTransitionReservation(work, false);

            Assert.That(_matchState.MissionTransitionStatus == MissionTransitionScheduleStatus.WaitingForParticipants &&
                _matchState.MissionTransitionDeadlineMilliseconds == ZeroDeadline, Is.True);
        }

        [Test]
        public void ReleaseMissionTransitionReservation_StaleReservation_ReturnsUnchangedResult()
        {
            StartControlledMatch();
            MissionTransitionWork work = ReserveTransitionWork(MissionAttemptStatus.Failed) with
            {
                MissionTransitionScheduleId = Guid.NewGuid()
            };

            MissionTransitionExecutionResult result = _matchUseCase.ReleaseMissionTransitionReservation(work, false);

            Assert.That(result.HasStateChanged, Is.False);
        }

        private void StartControlledMatch(int targetMissionCount = DefaultTargetMissions,
            int[] participantUserIds = null)
        {
            int[] participants = participantUserIds ?? new[] { FirstUserId, SecondUserId, ThirdUserId };
            _matchState = null;
            _currentTimestampMilliseconds = InitialTimestampMilliseconds;
            IMatchStateStore stateStore = Substitute.For<IMatchStateStore>();
            stateStore.GetOrCreateMatch(LobbyCode, Arg.Any<Func<MatchState>>())
                .Returns(callInfo => _matchState ?? (_matchState = callInfo.ArgAt<Func<MatchState>>(SecondArgIndex)()));
            stateStore.FindMatch(LobbyCode).Returns(_ => _matchState);
            stateStore.GetMatches().Returns(_ => _matchState == null
                ? Array.Empty<KeyValuePair<string, MatchState>>()
                : new[] { new KeyValuePair<string, MatchState>(LobbyCode, _matchState) });
            _deckDealer = Substitute.For<IMissionDeckDealer>();
            _deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = ThreePlayerTotalTricks,
                HandsBySeat = new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(DiamondFiveCardId) },
                    new[] { DeckRuleSet.GetCardById(DiamondNineCardId), DeckRuleSet.GetCardById(ClubTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubEightCardId), DeckRuleSet.GetCardById(HeartFourCardId) }
                }
            });
            _deckDealer.CreateMissionDeal(FourPlayers).Returns(_ => new MissionDeal
            {
                CaptainSeat = FirstSeat,
                TotalTricksInMission = FourPlayerTotalTricks,
                HandsBySeat = new IReadOnlyList<Card>[]
                {
                    new[] { DeckRuleSet.GetCardById(DiamondOneCardId), DeckRuleSet.GetCardById(DiamondFiveCardId) },
                    new[] { DeckRuleSet.GetCardById(DiamondNineCardId), DeckRuleSet.GetCardById(ClubTwoCardId) },
                    new[] { DeckRuleSet.GetCardById(ClubEightCardId), DeckRuleSet.GetCardById(HeartFourCardId) },
                    new[] { DeckRuleSet.GetCardById(SpadeThreeCardId), DeckRuleSet.GetCardById(SpadeSevenCardId) }
                }
            });
            _deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = DiamondOneCardId, IsRevealed = true }
            });
            _matchClock = Substitute.For<IMatchClock>();
            _matchClock.GetTimestampMilliseconds().Returns(_ => _currentTimestampMilliseconds);
            _participantPresence = Substitute.For<IMatchParticipantPresence>();
            ConfigurePresence(InitialConnectionVersion, Array.Empty<int>());
            _participantPresence.IsPresenceConfirmed(Arg.Any<MatchPresenceQuery>()).Returns(true);
            _identifierGenerator = new SequentialIdentifierGenerator();
            _matchUseCase = new MatchUseCase(stateStore, _deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = _matchClock,
                IdentifierGenerator = _identifierGenerator,
                ParticipantPresence = _participantPresence,
                ExperienceRepository = Substitute.For<IExperienceRepository>(),
                Logger = NullLoggerService.Instance
            });
            _matchUseCase.StartMatch(new MatchStartContext
            {
                LobbyCode = LobbyCode,
                LobbyInstanceId = Guid.NewGuid(),
                TargetMissionCount = targetMissionCount,
                ParticipantUserIds = participants
            });
        }

        private void ConfigurePresence(long connectionVersion, int[] missingParticipantUserIds)
        {
            _participantPresence.ReadPresence(Arg.Any<MatchPresenceQuery>()).Returns(_ => new MatchParticipantPresence
            {
                ConnectionVersion = connectionVersion,
                MissingParticipantUserIds = missingParticipantUserIds
            });
        }

        private void FinishCurrentMission(MissionAttemptStatus status)
        {
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = status
            });
        }

        private MissionTransitionWork ReserveTransitionWork(MissionAttemptStatus status)
        {
            FinishCurrentMission(status);
            _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            _currentTimestampMilliseconds += MissionTransitionPolicy.CountdownMilliseconds;
            IReadOnlyList<MissionTransitionWork> dueTransitions =
                _matchUseCase.TakeDueMissionTransitions(SinglePreparationLimit);
            return dueTransitions[FirstSeat];
        }

        private MissionRetryRequest CreateRetryRequest()
        {
            return new MissionRetryRequest
            {
                LobbyCode = LobbyCode,
                MatchId = _matchState.MatchId,
                MissionAttemptId = _matchState.MissionAttempt.MissionAttemptId,
                MissionRetrySubmissionId = Guid.NewGuid(),
                ExpectedMatchStateVersion = _matchState.MatchStateVersion
            };
        }
    }
}
