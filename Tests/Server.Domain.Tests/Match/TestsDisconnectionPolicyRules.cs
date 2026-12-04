using System;
using System.Collections.Generic;

using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests
{
    [TestFixture]
    public sealed class TestsDisconnectionPolicyRules
    {
        private const int BoundaryOffsetSeconds = 1;
        private const int SecondsBeforeBoundary =
            DisconnectionPolicyRules.ReconnectionGracePeriodSeconds - BoundaryOffsetSeconds;
        private const int ExactBoundarySeconds = DisconnectionPolicyRules.ReconnectionGracePeriodSeconds;
        private const int SecondsAfterBoundary =
            DisconnectionPolicyRules.ReconnectionGracePeriodSeconds + BoundaryOffsetSeconds;

        private const int ZeroPlayers = 0;
        private const int OnePlayer = 1;
        private const int TwoPlayers = 2;
        private const int ThreePlayers = LobbyRoomRules.MinimumPlayerLimit;
        private const int FourPlayers = LobbyRoomRules.MaximumPlayerLimit;

        private const byte SeatZero = 0;
        private const byte SeatOne = 1;
        private const byte SeatTwo = 2;

        private static readonly DateTime DisconnectedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [TestCase(SecondsBeforeBoundary, false)]
        [TestCase(ExactBoundarySeconds, true)]
        [TestCase(SecondsAfterBoundary, true)]
        public void HasGracePeriodExpired_ElapsedSeconds_HasExactBoundary(int elapsedSeconds, bool shouldHaveExpired)
        {
            DateTime evaluatedAtUtc = DisconnectedAtUtc.AddSeconds(elapsedSeconds);

            bool hasExpired = DisconnectionPolicyRules.HasGracePeriodExpired(DisconnectedAtUtc, evaluatedAtUtc);

            Assert.That(hasExpired, Is.EqualTo(shouldHaveExpired));
        }

        [TestCase(ZeroPlayers)]
        [TestCase(OnePlayer)]
        [TestCase(TwoPlayers)]
        public void ShouldReturnToLobbyImmediately_BelowMinimumPlayers_ReturnsTrue(int remainingPlayers)
        {
            int connectedPlayers = remainingPlayers;

            bool shouldReturn = DisconnectionPolicyRules.ShouldReturnToLobbyImmediately(connectedPlayers);

            Assert.That(shouldReturn, Is.True);
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void ShouldReturnToLobbyImmediately_AtOrAboveMinimumPlayers_ReturnsFalse(int remainingPlayers)
        {
            int connectedPlayers = remainingPlayers;

            bool shouldReturn = DisconnectionPolicyRules.ShouldReturnToLobbyImmediately(connectedPlayers);

            Assert.That(shouldReturn, Is.False);
        }

        [Test]
        public void ResolveRemainingPlayersDecision_BelowMinimumPlayersWithNullVotes_ReturnsReturnToLobby()
        {
            IReadOnlyDictionary<byte, DisconnectionResolutionOption> votes = null;

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                TwoPlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.ReturnToLobby));
        }

        [Test]
        public void ResolveRemainingPlayersDecision_BelowMinimumPlayersWithRestartVotes_ReturnsReturnToLobby()
        {
            Dictionary<byte, DisconnectionResolutionOption> votes = new Dictionary<byte, DisconnectionResolutionOption>
                {
                    [SeatZero] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatOne] = DisconnectionResolutionOption.RestartMissionWithThreePlayers
                };

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                TwoPlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.ReturnToLobby));
        }

        [Test]
        public void ResolveRemainingPlayersDecision_SingleReturnToLobbyVote_OverridesRestartVotes()
        {
            Dictionary<byte, DisconnectionResolutionOption> votes = new Dictionary<byte, DisconnectionResolutionOption>
                {
                    [SeatZero] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatOne] = DisconnectionResolutionOption.ReturnToLobby,
                    [SeatTwo] = DisconnectionResolutionOption.RestartMissionWithThreePlayers
                };

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                ThreePlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.ReturnToLobby));
        }

        [Test]
        public void ResolveRemainingPlayersDecision_UnanimousRestartVotes_ReturnsRestartMissionWithThreePlayers()
        {
            Dictionary<byte, DisconnectionResolutionOption> votes =
                new Dictionary<byte, DisconnectionResolutionOption>
                {
                    [SeatZero] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatOne] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatTwo] = DisconnectionResolutionOption.RestartMissionWithThreePlayers
                };

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                ThreePlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.RestartMissionWithThreePlayers));
        }

        [Test]
        public void ResolveRemainingPlayersDecision_NullVotesWithThreePlayers_ReturnsNone()
        {
            IReadOnlyDictionary<byte, DisconnectionResolutionOption> votes = null;

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                ThreePlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.None));
        }

        [Test]
        public void ResolveRemainingPlayersDecision_PartialRestartVotes_ReturnsNone()
        {
            Dictionary<byte, DisconnectionResolutionOption> votes = new Dictionary<byte, DisconnectionResolutionOption>
                {
                    [SeatZero] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatOne] = DisconnectionResolutionOption.RestartMissionWithThreePlayers
                };

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                ThreePlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.None));
        }

        [Test]
        public void ResolveRemainingPlayersDecision_ThreeVotesContainingNoneOption_ReturnsNone()
        {
            Dictionary<byte, DisconnectionResolutionOption> votes = new Dictionary<byte, DisconnectionResolutionOption>
                {
                    [SeatZero] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatOne] = DisconnectionResolutionOption.RestartMissionWithThreePlayers,
                    [SeatTwo] = DisconnectionResolutionOption.None
                };

            DisconnectionResolutionOption decision = DisconnectionPolicyRules.ResolveRemainingPlayersDecision(votes,
                ThreePlayers);

            Assert.That(decision, Is.EqualTo(DisconnectionResolutionOption.None));
        }
    }
}
