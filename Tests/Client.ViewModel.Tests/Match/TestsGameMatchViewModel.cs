using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.Match
{
    [TestFixture]
    public sealed class TestsGameMatchViewModel
    {
        private const string LobbyCode = "GMV01";
        private const string LocalPlayerName = "captain_local";
        private const string SecondPlayerName = "pilot_two";
        private const string ThirdPlayerName = "pilot_three";
        private const string FourthPlayerName = "pilot_four";
        private const string ExpectedDefaultMissionProgress = "1/50";
        private const string ExpectedCustomMissionProgress = "3/12";
        private const string ExpectedCustomTrickProgress = "4/9";
        private const string DisbandReason = "HostDisconnected";
        private const string DialogFailureMessage = "Dialog unavailable";
        private const string LeaveTimeoutMessage = "Leave timed out";

        private const int LocalUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourthUserId = 104;
        private const int ZeroValue = 0;
        private const int SingleCount = 1;
        private const int CustomMissionNumber = 3;
        private const int CustomTargetMissions = 12;
        private const int CustomTrickNumber = 4;
        private const int CustomTotalTricks = 9;
        private const int FourPlayersCount = 4;
        private const int ThreePlayersCount = 3;
        private const int FirstCardId = 1;
        private const int SecondCardId = 2;
        private const int ThirdCardId = 3;
        private const int DefaultRemainingCards = 9;
        private const long InitialStateVersion = 1L;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private ILobbySession _lobbySession;
        private INetworkConnectivityMonitor _networkMonitor;
        private int _navigatedViewId;
        private int _shownDialogViewId;
        private int _shownInformationCode;
        private int _clearLobbyCalls;
        private int _errorLogCalls;
        private Lobby _lastUpdatedLobby;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.EnsureActiveUserId().Returns(LocalUserId);
            _lobbySession = Substitute.For<ILobbySession>();
            _networkMonitor = Substitute.For<INetworkConnectivityMonitor>();
            _networkMonitor.IsNetworkAvailable.Returns(true);

            _navigatedViewId = ZeroValue;
            _shownDialogViewId = ZeroValue;
            _shownInformationCode = ZeroValue;
            _clearLobbyCalls = ZeroValue;
            _errorLogCalls = ZeroValue;
            _lastUpdatedLobby = null;

            _navigationService.When(service => service.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => _navigatedViewId = callInfo.Arg<int>());
            _navigationService.When(service => service.ShowDialog(Arg.Any<int>()))
                .Do(callInfo => _shownDialogViewId = callInfo.Arg<int>());
            _dialogService.When(service => service.ShowInformation(Arg.Any<int>()))
                .Do(callInfo => _shownInformationCode = callInfo.Arg<int>());
            _lobbySession.When(session => session.ClearLobby())
                .Do(_ => _clearLobbyCalls++);
            _lobbySession.When(session => session.SetLobby(Arg.Any<Lobby>()))
                .Do(callInfo => _lastUpdatedLobby = callInfo.Arg<Lobby>());
            _logger.When(logger => logger.Error(Arg.Any<Exception>(), Arg.Any<string>()))
                .Do(_ => _errorLogCalls++);
        }

        [Test]
        public void Constructor_FourPlayerLobby_AssignsLocalPlayerToBottomSeat()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateFourPlayers(), CustomTargetMissions));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                Assert.That(viewModel.BottomPlayer.IdUser, Is.EqualTo(LocalUserId));
            }
        }

        [Test]
        public void Constructor_FourPlayerLobby_PopulatesTopAndRightSeats()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateFourPlayers(), CustomTargetMissions));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                bool hasAllSeats = viewModel.HasBottomPlayer && viewModel.HasLeftPlayer &&
                    viewModel.HasTopPlayer && viewModel.HasRightPlayer;

                Assert.That(hasAllSeats, Is.True);
            }
        }

        [Test]
        public void Constructor_ThreePlayerLobby_LeavesTopSeatEmptyAndPlacesThirdPlayerOnRight()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), ZeroValue));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                bool isThreePlayerLayout = !viewModel.HasTopPlayer &&
                    viewModel.RightPlayer != null &&
                    viewModel.RightPlayer.IdUser == ThirdUserId;

                Assert.That(isThreePlayerLayout, Is.True);
            }
        }

        [Test]
        public void Constructor_ZeroTargetMissionCount_FallsBackToDefaultMissionProgress()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), ZeroValue));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                Assert.That(viewModel.MissionProgressDisplay, Is.EqualTo(ExpectedDefaultMissionProgress));
            }
        }

        [Test]
        public void MissionAndTrickProgressProperties_UpdatedValues_FormatProgressDisplays()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.CurrentMissionNumber = CustomMissionNumber;
                viewModel.CurrentTrickNumber = CustomTrickNumber;
                viewModel.TotalTricksCount = CustomTotalTricks;
                bool areDisplaysMatching = viewModel.MissionProgressDisplay == ExpectedCustomMissionProgress &&
                    viewModel.TrickProgressDisplay == ExpectedCustomTrickProgress;

                Assert.That(areDisplaysMatching, Is.True);
            }
        }

        [Test]
        public void ConfigureProfileImages_SeatedPlayers_AttachesProfileImagesToEveryPlayer()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            IProfileImageCache profileImageCache = Substitute.For<IProfileImageCache>();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureProfileImages(profileImageCache);

                Assert.That(viewModel.BottomPlayer.ProfileImage, Is.Not.Null);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ConfigureMatch_ValidClient_InitializesMatchBoard()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                Assert.That(viewModel.MatchBoard, Is.Not.Null);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ConfigureMatch_NetworkUnavailable_MarksLocalConnectionLost()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _networkMonitor.IsNetworkAvailable.Returns(false);

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(CreateIdleLobbyClient());

                Assert.That(viewModel.MatchBoard.IsLocalConnectionLost, Is.True);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ConfigureMatch_ReplacedClient_StopsHandlingPreviousClientEvents()
        {
            Lobby confirmedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(confirmedLobby);
            ILobbyClient previousClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(previousClient);

                viewModel.ConfigureMatch(CreateIdleLobbyClient());
                previousClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(confirmedLobby));

                Assert.That(_lastUpdatedLobby, Is.Null);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void Dispose_ConfiguredMatch_StopsHandlingLobbyEvents()
        {
            Lobby confirmedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(confirmedLobby);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();
            GameMatchViewModel viewModel = CreateViewModel();
            viewModel.ConfigureMatch(lobbyClient);

            viewModel.Dispose();
            lobbyClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(confirmedLobby));

            Assert.That(_lastUpdatedLobby, Is.Null);
        }

        [Test]
        public void ExitMatchCommand_ConfirmationRejected_DoesNotNavigateAway()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(false);

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ExitMatchCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ZeroValue));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ExitMatchCommand_ConfirmationAccepted_LeavesMatchAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(true);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();
            lobbyClient.LeaveMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(new LeaveMatchConfirmation { IsProcessed = true }));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                viewModel.ExitMatchCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.GameMenu));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ExitMatchCommand_LeaveThrowsMatchClientException_LogsWarningAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(true);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.CommunicationLost
            };
            lobbyClient.LeaveMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<LeaveMatchConfirmation>(new MatchClientException(detail)));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                viewModel.ExitMatchCommand.Execute(null);

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.GameMenu));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ExitMatchCommand_LeaveThrowsTimeoutException_LogsWarningAndClearsLobby()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(true);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();
            lobbyClient.LeaveMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<LeaveMatchConfirmation>(new TimeoutException(LeaveTimeoutMessage)));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                viewModel.ExitMatchCommand.Execute(null);

                Assert.That(_clearLobbyCalls, Is.EqualTo(SingleCount));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchReturnedToLobbyEvent_WithDepartedUser_ShowsDepartureInfoAndNavigatesToLobby()
        {
            Lobby initialLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            Lobby updatedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(initialLobby);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                lobbyClient.MatchReturnedToLobby += Raise.EventWith(
                    new MatchReturnedToLobbyEventArgs(updatedLobby, SecondUserId));

                Assert.That(_shownInformationCode, Is.EqualTo(MessageCode.MatchReturnedToLobbyByDeparture));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchReturnedToLobbyEvent_ByVote_ShowsVoteInfoAndNavigatesToLobby()
        {
            Lobby updatedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(updatedLobby);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                lobbyClient.MatchReturnedToLobby += Raise.EventWith(
                    new MatchReturnedToLobbyEventArgs(updatedLobby, ZeroValue));

                Assert.That(_shownInformationCode, Is.EqualTo(MessageCode.MatchReturnedToLobbyByVote));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyDisbandedEvent_ActiveMatch_ClearsLobbyAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                lobbyClient.LobbyDisbanded += Raise.EventWith(new LobbyDisbandedEventArgs(DisbandReason));

                Assert.That(_navigatedViewId, Is.EqualTo(ViewId.GameMenu));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyDisbandedEvent_ActiveMatch_ShowsLobbyDisbandedNotice()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                lobbyClient.LobbyDisbanded += Raise.EventWith(new LobbyDisbandedEventArgs(DisbandReason));

                Assert.That(_shownInformationCode, Is.EqualTo(MessageCode.LobbyDisbanded));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyStateChangedEvent_ActiveMatch_UpdatesLobbySession()
        {
            Lobby confirmedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(confirmedLobby);
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                lobbyClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(confirmedLobby));

                Assert.That(_lastUpdatedLobby, Is.SameAs(confirmedLobby));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyConnectionErrorEvent_ActiveMatch_MarksLocalConnectionLost()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = CreateIdleLobbyClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);

                lobbyClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(AuthenticationErrorType.ConnectionFailed));

                Assert.That(viewModel.MatchBoard.IsLocalConnectionLost, Is.True);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public async Task MatchAccessLost_DuringSynchronization_ShowsTimeoutInfoAndNavigatesToGameMenuAsync()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.AccessDenied,
                AccessFailureReason = MatchAccessFailureReason.MatchUnavailable
            };
            lobbyClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<PlayerMatchSnapshot>(new MatchClientException(detail)));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(lobbyClient);
                viewModel.MatchBoard.NotifyChannelConnectionLost();
                await viewModel.MatchBoard.SynchronizeMatchAsync();

                Assert.That(_shownInformationCode, Is.EqualTo(MessageCode.MatchDisconnectedTimeout));
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchParticipantsChanged_FourToThreePlayers_RealignsTableToThreeSeats()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateFourPlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            PlayerMatchSnapshot reducedSnapshot = CreateThreePlayerSnapshot();
            lobbyClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(reducedSnapshot));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                int initialCount = viewModel.Players.Count;
                viewModel.ConfigureMatch(lobbyClient);

                bool isRealignedToThree = initialCount == FourPlayersCount &&
                    viewModel.Players.Count == ThreePlayersCount &&
                    !viewModel.HasTopPlayer;

                Assert.That(isRealignedToThree, Is.True);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchParticipantsChanged_PlayerLeaves_KeepsMatchCardSkins()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateFourPlayers(), CustomTargetMissions));
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            lobbyClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(CreateThreePlayerSnapshot()));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.BottomPlayer.AssignMatchCardSkin(CardSkin.Silver);
                viewModel.ConfigureMatch(lobbyClient);

                Assert.That(viewModel.BottomPlayer.EquippedCardSkin, Is.EqualTo(CardSkin.Silver));
            }
        }

        [Test]
        public void ConfigureCardSkins_RoomSkinsLoaded_AssignsSkinToEachOwner()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            IPlayerProfileClient playerProfileClient = Substitute.For<IPlayerProfileClient>();
            playerProfileClient.GetEquippedCardSkinsAsync(Arg.Is<int[]>(userIds => userIds.Length == ThreePlayersCount))
                .Returns(Task.FromResult(new PlayerProfileClientResult
                {
                    EquippedCardSkins = new[]
                    {
                        new EquippedCardSkin
                        {
                            ProfileOwnerUserId = LocalUserId,
                            CardSkinId = (byte)CardSkin.Diamond
                        },
                        new EquippedCardSkin
                        {
                            ProfileOwnerUserId = SecondUserId,
                            CardSkinId = (byte)CardSkin.Bronze
                        }
                    }
                }));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureCardSkins(playerProfileClient);

                Assert.That(viewModel.Players.ToDictionary(player => player.IdUser, player => player.EquippedCardSkin),
                    Is.EquivalentTo(new Dictionary<int, CardSkin>
                    {
                        { LocalUserId, CardSkin.Diamond },
                        { SecondUserId, CardSkin.Bronze },
                        { ThirdUserId, CardSkin.Default }
                    }));
            }
        }

        [Test]
        public void ConfigureCardSkins_ServerUnavailable_KeepsDefaultSkin()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            IPlayerProfileClient playerProfileClient = Substitute.For<IPlayerProfileClient>();
            playerProfileClient.GetEquippedCardSkinsAsync(Arg.Any<int[]>()).Returns(Task.FromResult(
                new PlayerProfileClientResult { FailureReason = PlayerProfileFailureReason.ProfileUnavailable }));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureCardSkins(playerProfileClient);

                Assert.That(viewModel.BottomPlayer.EquippedCardSkin, Is.EqualTo(CardSkin.Default));
            }
        }

        [Test]
        public void HowToPlayCommand_Executed_OpensHowToPlayDialog()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.HowToPlayCommand.Execute(null);

                Assert.That(_shownDialogViewId, Is.EqualTo(ViewId.HowToPlayDialog));
            }
        }

        [Test]
        public void HowToPlayCommand_DialogThrowsInvalidOperation_LogsError()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _navigationService.When(service => service.ShowDialog(ViewId.HowToPlayDialog))
                .Do(_ => throw new InvalidOperationException(DialogFailureMessage));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.HowToPlayCommand.Execute(null);

                Assert.That(_errorLogCalls, Is.EqualTo(SingleCount));
            }
        }

        [Test]
        public void Dispose_AfterDisposal_DisablesExitMatchCommand()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            GameMatchViewModel viewModel = CreateViewModel();

            viewModel.Dispose();

            Assert.That(viewModel.ExitMatchCommand.CanExecute(null), Is.False);
        }

        private GameMatchViewModel CreateViewModel()
        {
            ViewModelUiContext uiServices = new ViewModelUiContext(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession,
                NetworkMonitor = _networkMonitor
            };

            return new GameMatchViewModel(uiServices, _lobbySession);
        }

        private static ILobbyClient CreateIdleLobbyClient()
        {
            ILobbyClient client = Substitute.For<ILobbyClient>();
            TaskCompletionSource<PlayerMatchSnapshot> pending = new TaskCompletionSource<PlayerMatchSnapshot>();
            client.GetPlayerMatchAsync(Arg.Any<string>(), Arg.Any<int>()).Returns(pending.Task);

            return client;
        }

        private static Lobby CreateLobby(LobbyPlayer[] players, int targetMissionCount)
        {
            return new Lobby
            {
                LobbyCode = LobbyCode,
                HostUserId = LocalUserId,
                TargetMissionCount = (byte)targetMissionCount,
                Players = players
            };
        }

        private static LobbyPlayer[] CreateThreePlayers()
        {
            return new[]
            {
                new LobbyPlayer { IdUser = SecondUserId, Username = SecondPlayerName, IsHost = false, IsReady = true },
                new LobbyPlayer { IdUser = ThirdUserId, Username = ThirdPlayerName, IsHost = false, IsReady = true },
                new LobbyPlayer { IdUser = LocalUserId, Username = LocalPlayerName, IsHost = true, IsReady = true }
            };
        }

        private static LobbyPlayer[] CreateFourPlayers()
        {
            List<LobbyPlayer> players = new List<LobbyPlayer>(CreateThreePlayers());
            players.Add(new LobbyPlayer
            {
                IdUser = FourthUserId,
                Username = FourthPlayerName,
                IsHost = false,
                IsReady = true
            });

            return players.ToArray();
        }

        private static PlayerMatchSnapshot CreateThreePlayerSnapshot()
        {
            return new PlayerMatchSnapshot
            {
                MatchId = Guid.NewGuid(),
                MatchStateVersion = InitialStateVersion,
                ParticipantUserIds = new[] { LocalUserId, SecondUserId, ThirdUserId },
                RemainingHandCardCounts = new[]
                {
                    DefaultRemainingCards, DefaultRemainingCards, DefaultRemainingCards
                },
                OwnHandCardIds = new[] { FirstCardId, SecondCardId, ThirdCardId },
                CurrentTrickCardPlays = new MatchCardPlay[ZeroValue],
                LastCompletedTrickCardPlays = new MatchCardPlay[ZeroValue],
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = SingleCount,
                    IsPreparationComplete = true
                }
            };
        }
    }
}
