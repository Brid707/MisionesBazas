using Domain;
using NUnit.Framework;

namespace Server.Domain.Tests.Lobby
{
    [TestFixture]
    public sealed class TestsLobbyRoomRules
    {
        private const byte ZeroMissionCount = 0;
        private const byte MidRangeMissionCount = 25;
        private const byte AboveMaxMissionCount = 51;
        private const byte MaximumByteValue = 255;

        private const byte ZeroPlayerLimit = 0;
        private const byte BelowMinPlayerLimit = 2;
        private const byte AboveMaxPlayerLimit = 5;

        private const int NegativePlayerCount = -1;
        private const int ZeroPlayers = 0;
        private const int OnePlayer = 1;
        private const int TwoPlayers = 2;
        private const int ThreePlayers = 3;
        private const int FourPlayers = 4;
        private const int FivePlayers = 5;

        private const byte ZeroRoomStatus = 0;
        private const byte UnknownRoomStatus = 99;

        [TestCase(LobbyRoomRules.MinimumTargetMissionCount, LobbyRoomRules.MinimumPlayerLimit, ThreePlayers)]
        [TestCase(LobbyRoomRules.MaximumTargetMissionCount, LobbyRoomRules.MaximumPlayerLimit, FourPlayers)]
        [TestCase(LobbyRoomRules.DefaultTargetMissionCount, LobbyRoomRules.MaximumPlayerLimit, OnePlayer)]
        [TestCase(LobbyRoomRules.DefaultTargetMissionCount, LobbyRoomRules.MinimumPlayerLimit, ZeroPlayers)]
        public void IsConfigurationValid_ValuesWithinDomainBounds_ReturnsTrue(byte targetMissionCount,
            byte playerLimit, int currentPlayerCount)
        {
            byte missions = targetMissionCount;

            bool isValid = LobbyRoomRules.IsConfigurationValid(missions, playerLimit, currentPlayerCount);

            Assert.That(isValid, Is.True);
        }

        [TestCase(ZeroMissionCount, LobbyRoomRules.DefaultPlayerLimit, OnePlayer)]
        [TestCase(AboveMaxMissionCount, LobbyRoomRules.DefaultPlayerLimit, OnePlayer)]
        [TestCase(LobbyRoomRules.DefaultTargetMissionCount, BelowMinPlayerLimit, OnePlayer)]
        [TestCase(LobbyRoomRules.DefaultTargetMissionCount, AboveMaxPlayerLimit, OnePlayer)]
        [TestCase(LobbyRoomRules.DefaultTargetMissionCount, LobbyRoomRules.MinimumPlayerLimit, FourPlayers)]
        [TestCase(LobbyRoomRules.DefaultTargetMissionCount, LobbyRoomRules.MaximumPlayerLimit, FivePlayers)]
        public void IsConfigurationValid_OutOfBoundsOrExceedingCapacity_ReturnsFalse(byte targetMissionCount,
            byte playerLimit, int currentPlayerCount)
        {
            byte missions = targetMissionCount;

            bool isValid = LobbyRoomRules.IsConfigurationValid(missions, playerLimit, currentPlayerCount);

            Assert.That(isValid, Is.False);
        }

        [TestCase(LobbyRoomRules.MinimumTargetMissionCount)]
        [TestCase(MidRangeMissionCount)]
        [TestCase(LobbyRoomRules.MaximumTargetMissionCount)]
        public void ResolveTargetMissionCount_RequestedWithinBounds_ReturnsRequestedCount(byte requestedCount)
        {
            byte requested = requestedCount;

            byte resolved = LobbyRoomRules.ResolveTargetMissionCount(requested);

            Assert.That(resolved, Is.EqualTo(requested));
        }

        [TestCase(ZeroMissionCount)]
        [TestCase(AboveMaxMissionCount)]
        [TestCase(MaximumByteValue)]
        public void ResolveTargetMissionCount_RequestedOutOfBounds_ReturnsDefaultCount(byte requestedCount)
        {
            byte requested = requestedCount;

            byte resolved = LobbyRoomRules.ResolveTargetMissionCount(requested);

            Assert.That(resolved, Is.EqualTo(LobbyRoomRules.DefaultTargetMissionCount));
        }

        [TestCase(LobbyRoomRules.MinimumPlayerLimit)]
        [TestCase(LobbyRoomRules.MaximumPlayerLimit)]
        public void ResolvePlayerLimit_RequestedWithinBounds_ReturnsRequestedLimit(byte requestedLimit)
        {
            byte requested = requestedLimit;

            byte resolved = LobbyRoomRules.ResolvePlayerLimit(requested);

            Assert.That(resolved, Is.EqualTo(requested));
        }

        [TestCase(ZeroPlayerLimit)]
        [TestCase(BelowMinPlayerLimit)]
        [TestCase(AboveMaxPlayerLimit)]
        [TestCase(MaximumByteValue)]
        public void ResolvePlayerLimit_RequestedOutOfBounds_ReturnsDefaultLimit(byte requestedLimit)
        {
            byte requested = requestedLimit;

            byte resolved = LobbyRoomRules.ResolvePlayerLimit(requested);

            Assert.That(resolved, Is.EqualTo(LobbyRoomRules.DefaultPlayerLimit));
        }

        [TestCase(ZeroPlayers, LobbyRoomRules.MinimumPlayerLimit)]
        [TestCase(TwoPlayers, LobbyRoomRules.MinimumPlayerLimit)]
        [TestCase(ThreePlayers, LobbyRoomRules.MaximumPlayerLimit)]
        public void HasAvailableSlot_BelowPlayerLimit_ReturnsTrue(int currentPlayerCount, byte playerLimit)
        {
            int players = currentPlayerCount;

            bool hasSlot = LobbyRoomRules.HasAvailableSlot(players, playerLimit);

            Assert.That(hasSlot, Is.True);
        }

        [TestCase(ThreePlayers, LobbyRoomRules.MinimumPlayerLimit)]
        [TestCase(FourPlayers, LobbyRoomRules.MaximumPlayerLimit)]
        [TestCase(FivePlayers, LobbyRoomRules.MaximumPlayerLimit)]
        [TestCase(NegativePlayerCount, LobbyRoomRules.MaximumPlayerLimit)]
        public void HasAvailableSlot_FullExceededOrNegativeCount_ReturnsFalse(int currentPlayerCount, byte playerLimit)
        {
            int players = currentPlayerCount;

            bool hasSlot = LobbyRoomRules.HasAvailableSlot(players, playerLimit);

            Assert.That(hasSlot, Is.False);
        }

        [Test]
        public void IsRoomWaitingForPlayers_WaitingStatus_ReturnsTrue()
        {
            byte roomStatus = LobbyRoomRules.StatusWaiting;

            bool isWaiting = LobbyRoomRules.IsRoomWaitingForPlayers(roomStatus);

            Assert.That(isWaiting, Is.True);
        }

        [TestCase(LobbyRoomRules.StatusInGame)]
        [TestCase(LobbyRoomRules.StatusClosed)]
        [TestCase(ZeroRoomStatus)]
        [TestCase(UnknownRoomStatus)]
        public void IsRoomWaitingForPlayers_NonWaitingStatus_ReturnsFalse(byte candidateStatus)
        {
            byte roomStatus = candidateStatus;

            bool isWaiting = LobbyRoomRules.IsRoomWaitingForPlayers(roomStatus);

            Assert.That(isWaiting, Is.False);
        }

        [TestCase(ThreePlayers)]
        [TestCase(FourPlayers)]
        public void CanLaunchMatch_MinimumPlayersReadyAndWaiting_ReturnsTrue(int currentPlayerCount)
        {
            int players = currentPlayerCount;

            bool canLaunch = LobbyRoomRules.CanLaunchMatch(players, true, LobbyRoomRules.StatusWaiting);

            Assert.That(canLaunch, Is.True);
        }

        [TestCase(TwoPlayers, true, LobbyRoomRules.StatusWaiting)]
        [TestCase(ThreePlayers, false, LobbyRoomRules.StatusWaiting)]
        [TestCase(ThreePlayers, true, LobbyRoomRules.StatusInGame)]
        [TestCase(FourPlayers, true, LobbyRoomRules.StatusClosed)]
        public void CanLaunchMatch_UnmetPrecondition_ReturnsFalse(int currentPlayerCount, bool isEveryPlayerReady,
            byte roomStatus)
        {
            int players = currentPlayerCount;

            bool canLaunch = LobbyRoomRules.CanLaunchMatch(players, isEveryPlayerReady, roomStatus);

            Assert.That(canLaunch, Is.False);
        }
    }
}
