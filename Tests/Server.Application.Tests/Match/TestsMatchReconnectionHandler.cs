using System;
using System.Collections.Generic;
using System.Linq;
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
    public sealed class TestsMatchReconnectionHandler
    {
        private const string LobbyCode = "REC09";
        private const string UnknownLobbyCode = "ZZZ99";
        private const string WhitespaceLobbyCode = "   ";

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
        private const int ZeroCount = 0;
        private const int SingleResultCount = 1;
        private const int ThreePlayerTotalTricks = 13;
        private const int FourPlayerTotalTricks = 10;

        private const long ZeroVersion = 0L;
        private const long InitialTimestampMilliseconds = 1000L;
        private const long MillisecondsPerSecond = 1000L;
        private const long HalfSilentToleranceMilliseconds = 3000L;
        private const long SilentToleranceMilliseconds =
            MissionTransitionPolicy.PresenceLeaseSeconds * MillisecondsPerSecond;
        private const long GracePeriodMilliseconds =
            DisconnectionPolicy.ReconnectionGracePeriodSeconds * MillisecondsPerSecond;
        private const int HalfDivisor = 2;
        private const long HalfGracePeriodMilliseconds = GracePeriodMilliseconds / HalfDivisor;
        private const int ExpectedHalfGraceRemainingSeconds =
            DisconnectionPolicy.ReconnectionGracePeriodSeconds / HalfDivisor;
        private const long InitialConnectionVersion = 1L;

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
        private MatchUseCase _matchUseCase;
        private long _currentTimestampMilliseconds;

        [Test]
        public void MarkParticipantReconnected_WhitespaceLobbyCode_ReturnsUnchangedZeroVersion()
        {
            StartPlayingPhaseMatch();

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(WhitespaceLobbyCode, FirstUserId);

            Assert.That(!commit.HasStateChanged && commit.CommittedMatchStateVersion == ZeroVersion, Is.True);
        }

        [Test]
        public void MarkParticipantReconnected_UnknownLobbyCode_ReturnsUnchangedZeroVersion()
        {
            StartPlayingPhaseMatch();

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(UnknownLobbyCode, FirstUserId);

            Assert.That(!commit.HasStateChanged && commit.CommittedMatchStateVersion == ZeroVersion, Is.True);
        }

        [Test]
        public void MarkParticipantReconnected_OutsiderParticipant_ReturnsUnchangedWithCurrentVersion()
        {
            StartPlayingPhaseMatch();
            long expectedVersion = _matchState.MatchStateVersion;

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(LobbyCode, OutsiderUserId);

            Assert.That(!commit.HasStateChanged && commit.CommittedMatchStateVersion == expectedVersion, Is.True);
        }

        [Test]
        public void MarkParticipantReconnected_DepartedParticipant_ReturnsUnchangedWithCurrentVersion()
        {
            StartPlayingPhaseMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);
            long expectedVersion = _matchState.MatchStateVersion;

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(LobbyCode, FourthUserId);

            Assert.That(!commit.HasStateChanged && commit.CommittedMatchStateVersion == expectedVersion, Is.True);
        }

        [Test]
        public void MarkParticipantReconnected_ActiveParticipantNotInGrace_ReturnsUnchanged()
        {
            StartPlayingPhaseMatch();

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(LobbyCode, FirstUserId);

            Assert.That(commit.HasStateChanged, Is.False);
        }

        [Test]
        public void MarkParticipantReconnected_SingleDisconnectedPlayerInGrace_ResumesPreviousPhase()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(LobbyCode, ThirdUserId);

            Assert.That(commit.HasStateChanged && !_matchState.ReconnectionState.IsPauseActive &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PlayingTricks, Is.True);
        }

        [Test]
        public void MarkParticipantReconnected_OneOfTwoDisconnectedPlayers_KeepsPausedAndBumpsVersion()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { SecondUserId, ThirdUserId });
            long versionBeforeReconnect = _matchState.MatchStateVersion;

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(LobbyCode, SecondUserId);

            Assert.That(commit.HasStateChanged && commit.CommittedMatchStateVersion > versionBeforeReconnect &&
                _matchState.ReconnectionState.IsPauseActive &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PausedByDisconnection, Is.True);
        }

        [Test]
        public void MarkParticipantReconnected_DuringActiveDepartureVote_KeepsPausedByDisconnection()
        {
            StartPlayingPhaseMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            TriggerGracePauseForParticipants(new[] { ThirdUserId });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);

            MatchReconnectionCommit commit = _matchUseCase.MarkParticipantReconnected(LobbyCode, ThirdUserId);

            Assert.That(commit.HasStateChanged &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PausedByDisconnection, Is.True);
        }

        [Test]
        public void GetPlayerMatch_DisconnectedPlayerInGrace_ReconnectsAndResumesPreviousPhase()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });

            PlayerMatchSnapshot snapshot = _matchUseCase.GetPlayerMatch(LobbyCode, ThirdUserId);

            Assert.That(snapshot != null && !_matchState.ReconnectionState.IsPauseActive &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PlayingTricks, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_AllParticipantsConnected_ReturnsEmpty()
        {
            StartPlayingPhaseMatch();

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void EvaluateActiveMatchPresences_TerminatedCampaignCompletedMatch_SkipsMonitoring()
        {
            StartPlayingPhaseMatch(targetMissionCount: MissionCatalog.MinimumMissionNumber);
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.Finished,
                Status = MissionAttemptStatus.Succeeded
            });
            ConfigureMissingParticipants(new[] { ThirdUserId });

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void EvaluateActiveMatchPresences_FirstObservationOfMissingPlayer_DoesNotPauseYet()
        {
            StartPlayingPhaseMatch();
            ConfigureMissingParticipants(new[] { ThirdUserId });

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == ZeroCount && !_matchState.ReconnectionState.IsPauseActive, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_BeforeSilentToleranceElapsed_DoesNotProbeOrPause()
        {
            StartPlayingPhaseMatch();
            ConfigureMissingParticipants(new[] { ThirdUserId });
            _matchUseCase.EvaluateActiveMatchPresences();
            _currentTimestampMilliseconds += HalfSilentToleranceMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == ZeroCount && !_matchState.ReconnectionState.IsPauseActive, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_AfterSilentToleranceWithResponsiveProbe_DoesNotPause()
        {
            StartPlayingPhaseMatch();
            ConfigureMissingParticipants(new[] { ThirdUserId });
            _participantPresence.IsParticipantResponsive(Arg.Any<MatchPresenceQuery>()).Returns(true);
            _matchUseCase.EvaluateActiveMatchPresences();
            _currentTimestampMilliseconds += SilentToleranceMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == ZeroCount && !_matchState.ReconnectionState.IsPauseActive, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_AfterSilentToleranceWithUnresponsiveProbe_StartsGracePause()
        {
            StartPlayingPhaseMatch();
            ConfigureMissingParticipants(new[] { ThirdUserId });
            _participantPresence.IsParticipantResponsive(Arg.Any<MatchPresenceQuery>()).Returns(false);
            _matchUseCase.EvaluateActiveMatchPresences();
            _currentTimestampMilliseconds += SilentToleranceMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == SingleResultCount && results[FirstSeat].HasStateChanged &&
                _matchState.ReconnectionState.IsPauseActive &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PausedByDisconnection, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_SecondUnresponsivePlayerWhilePaused_AddsToGraceAndBumpsVersion()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });
            ConfigureMissingParticipants(new[] { SecondUserId, ThirdUserId });
            _matchUseCase.EvaluateActiveMatchPresences();
            long versionBeforeSecondPause = _matchState.MatchStateVersion;
            _currentTimestampMilliseconds += SilentToleranceMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == SingleResultCount &&
                results[FirstSeat].CommittedMatchStateVersion > versionBeforeSecondPause &&
                _matchState.ReconnectionState.HasGracePeriod(SecondUserId), Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_MissingPlayerReturnsInPresenceRead_ResumesPhase()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });
            ConfigureMissingParticipants(Array.Empty<int>());

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == SingleResultCount && results[FirstSeat].HasStateChanged &&
                !_matchState.ReconnectionState.IsPauseActive &&
                _matchState.MissionAttempt.Phase == MissionAttemptPhase.PlayingTricks, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_BeforeGraceDeadlineExpires_ReturnsEmpty()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });
            _currentTimestampMilliseconds += HalfGracePeriodMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count, Is.EqualTo(ZeroCount));
        }

        [Test]
        public void EvaluateActiveMatchPresences_AtGraceDeadlineExpiry_ReportsExpiredParticipantUserId()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });
            _currentTimestampMilliseconds += GracePeriodMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == SingleResultCount &&
                results[FirstSeat].ExpiredParticipantUserIds.SequenceEqual(new[] { ThirdUserId }), Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_DepartedPlayerMissingFromPresence_IgnoresDepartedParticipant()
        {
            StartPlayingPhaseMatch(new[] { FirstUserId, SecondUserId, ThirdUserId, FourthUserId });
            _matchUseCase.LeaveMatch(LobbyCode, FourthUserId);
            ConfigureMissingParticipants(new[] { FourthUserId });
            _matchUseCase.EvaluateActiveMatchPresences();
            _currentTimestampMilliseconds += SilentToleranceMilliseconds;

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == ZeroCount && !_matchState.ReconnectionState.HasGracePeriod(FourthUserId),
                Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_NullMissingParticipantsArray_TreatsAllActiveAsConnected()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId });
            ConfigureMissingParticipants(null);

            IReadOnlyList<MatchPresenceEvaluationResult> results = _matchUseCase.EvaluateActiveMatchPresences();

            Assert.That(results.Count == SingleResultCount && !_matchState.ReconnectionState.IsPauseActive, Is.True);
        }

        [Test]
        public void EvaluateActiveMatchPresences_ActiveGracePeriod_TracksOrderedUsersAndRemainingSeconds()
        {
            StartPlayingPhaseMatch();
            TriggerGracePauseForParticipants(new[] { ThirdUserId, SecondUserId });
            _currentTimestampMilliseconds += HalfGracePeriodMilliseconds;

            int remainingSeconds =
                _matchState.ReconnectionState.GetRemainingGraceSeconds(_currentTimestampMilliseconds);

            Assert.That(remainingSeconds == ExpectedHalfGraceRemainingSeconds &&
                _matchState.ReconnectionState.GetOrderedDisconnectedUserIds()
                    .SequenceEqual(new[] { SecondUserId, ThirdUserId }), Is.True);
        }

        private void StartPlayingPhaseMatch(int[] participantUserIds = null,
            int targetMissionCount = DefaultTargetMissions)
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
            IMissionDeckDealer deckDealer = Substitute.For<IMissionDeckDealer>();
            deckDealer.CreateMissionDeal(ThreePlayers).Returns(_ => new MissionDeal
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
            deckDealer.CreateMissionDeal(FourPlayers).Returns(_ => new MissionDeal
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
            deckDealer.CreateMissionObjectives(Arg.Any<MissionDefinition>()).Returns(_ => new[]
            {
                new MissionObjective { CardId = DiamondOneCardId, IsRevealed = true }
            });
            _matchClock = Substitute.For<IMatchClock>();
            _matchClock.GetTimestampMilliseconds().Returns(_ => _currentTimestampMilliseconds);
            _participantPresence = Substitute.For<IMatchParticipantPresence>();
            ConfigureMissingParticipants(Array.Empty<int>());
            _participantPresence.IsParticipantResponsive(Arg.Any<MatchPresenceQuery>()).Returns(false);
            _matchUseCase = new MatchUseCase(stateStore, deckDealer, new MatchExecutionDependencyContext
            {
                MatchClock = _matchClock,
                IdentifierGenerator = new SequentialIdentifierGenerator(),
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
            _matchState.CommitMissionAttemptUpdate(_matchState.MissionAttempt with
            {
                Phase = MissionAttemptPhase.PlayingTricks
            });
        }

        private void ConfigureMissingParticipants(int[] missingParticipantUserIds)
        {
            _participantPresence.ReadPresence(Arg.Any<MatchPresenceQuery>()).Returns(_ => new MatchParticipantPresence
            {
                ConnectionVersion = InitialConnectionVersion,
                MissingParticipantUserIds = missingParticipantUserIds
            });
        }

        private void TriggerGracePauseForParticipants(int[] missingParticipantUserIds)
        {
            ConfigureMissingParticipants(missingParticipantUserIds);
            _participantPresence.IsParticipantResponsive(Arg.Any<MatchPresenceQuery>()).Returns(false);
            _matchUseCase.EvaluateActiveMatchPresences();
            _currentTimestampMilliseconds += SilentToleranceMilliseconds;
            _matchUseCase.EvaluateActiveMatchPresences();
        }
    }
}
