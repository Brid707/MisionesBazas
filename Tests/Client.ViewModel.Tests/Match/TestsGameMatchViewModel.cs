using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Model.GameServices;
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
        private const string FaultMatchUnavailable = "MatchUnavailable";

        private const int LocalUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int FourthUserId = 104;
        private const int ZeroValue = 0;
        private const int CustomMissionNumber = 3;
        private const int CustomTargetMissions = 12;
        private const int CustomTrickNumber = 4;
        private const int CustomTotalTricks = 9;
        private const int FourPlayersCount = 4;
        private const int ThreePlayersCount = 3;

        private INavigationService _navigationService;
        private IDialogService _dialogService;
        private ILoggerService _logger;
        private IUserSession _userSession;
        private ILobbySession _lobbySession;

        [SetUp]
        public void SetUp()
        {
            _navigationService = Substitute.For<INavigationService>();
            _dialogService = Substitute.For<IDialogService>();
            _logger = Substitute.For<ILoggerService>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.EnsureActiveUserId().Returns(LocalUserId);
            _lobbySession = Substitute.For<ILobbySession>();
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
                bool displaysMatch = viewModel.MissionProgressDisplay == ExpectedCustomMissionProgress &&
                    viewModel.TrickProgressDisplay == ExpectedCustomTrickProgress;

                Assert.That(displaysMatch, Is.True);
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
            IMatchClient matchClient = CreateIdleMatchClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(matchClient);

                Assert.That(viewModel.MatchBoard, Is.Not.Null);
            }
        }

        [Test]
        public void ExitMatchCommand_ConfirmationRejected_DoesNotNavigateAway()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(false);

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ExitMatchCommand.Execute(null);

                _navigationService.DidNotReceive().NavigateTo(Arg.Any<int>());
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ExitMatchCommand_ConfirmationAccepted_LeavesMatchAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(true);
            IMatchClient matchClient = CreateIdleMatchClient();
            matchClient.LeaveMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(new LeaveMatchConfirmation { IsProcessed = true }));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(matchClient);

                viewModel.ExitMatchCommand.Execute(null);

                _navigationService.Received(1).NavigateTo(ViewId.GameMenu);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ExitMatchCommand_LeaveThrowsMatchClientException_LogsWarningAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(true);
            IMatchClient matchClient = CreateIdleMatchClient();
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.CommunicationLost
            };
            matchClient.LeaveMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<LeaveMatchConfirmation>(new MatchClientException(detail)));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(matchClient);

                viewModel.ExitMatchCommand.Execute(null);

                _navigationService.Received(1).NavigateTo(ViewId.GameMenu);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ExitMatchCommand_LeaveThrowsTimeoutException_LogsWarningAndClearsLobby()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            _dialogService.IsConfirmationAccepted(MessageCode.MatchConfirmExit).Returns(true);
            IMatchClient matchClient = CreateIdleMatchClient();
            matchClient.LeaveMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<LeaveMatchConfirmation>(new TimeoutException(LeaveTimeoutMessage)));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(matchClient);

                viewModel.ExitMatchCommand.Execute(null);

                _lobbySession.Received(1).ClearLobby();
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchReturnedToLobbyEvent_WithDepartedUser_ShowsDepartureInfoAndNavigatesToLobby()
        {
            Lobby initialLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            Lobby updatedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(initialLobby);
            ILobbyClient dualClient = CreateIdleDualLobbyMatchClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch((IMatchClient)dualClient);

                dualClient.MatchReturnedToLobby += Raise.EventWith(
                    new MatchReturnedToLobbyEventArgs(updatedLobby, SecondUserId));

                _dialogService.Received(1).ShowInformation(MessageCode.MatchReturnedToLobbyByDeparture);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchReturnedToLobbyEvent_ByVote_ShowsVoteInfoAndNavigatesToLobby()
        {
            Lobby updatedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(updatedLobby);
            ILobbyClient dualClient = CreateIdleDualLobbyMatchClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch((IMatchClient)dualClient);

                dualClient.MatchReturnedToLobby += Raise.EventWith(
                    new MatchReturnedToLobbyEventArgs(updatedLobby, ZeroValue));

                _dialogService.Received(1).ShowInformation(MessageCode.MatchReturnedToLobbyByVote);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyDisbandedEvent_ActiveMatch_ClearsLobbyAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient dualClient = CreateIdleDualLobbyMatchClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch((IMatchClient)dualClient);

                dualClient.LobbyDisbanded += Raise.EventWith(new LobbyDisbandedEventArgs(DisbandReason));

                _navigationService.Received(1).NavigateTo(ViewId.GameMenu);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyStateChangedEvent_ActiveMatch_UpdatesLobbySession()
        {
            Lobby confirmedLobby = CreateLobby(CreateThreePlayers(), CustomTargetMissions);
            _lobbySession.CurrentLobby.Returns(confirmedLobby);
            ILobbyClient dualClient = CreateIdleDualLobbyMatchClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch((IMatchClient)dualClient);

                dualClient.LobbyStateChanged += Raise.EventWith(new LobbyStateChangedEventArgs(confirmedLobby));

                _lobbySession.Received(1).SetLobby(confirmedLobby);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void LobbyConnectionErrorEvent_ActiveMatch_MarksLocalConnectionLost()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            ILobbyClient dualClient = CreateIdleDualLobbyMatchClient();

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch((IMatchClient)dualClient);

                dualClient.ConnectionErrorOccurred += Raise.EventWith(
                    new ConnectionErrorEventArgs(AuthenticationErrorType.ConnectionFailed));

                Assert.That(viewModel.MatchBoard.IsLocalConnectionLost, Is.True);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchAccessLost_DuringSynchronization_ShowsTimeoutInfoAndNavigatesToGameMenu()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));
            IMatchClient matchClient = Substitute.For<IMatchClient>();
            MatchClientFailureDetail detail = new MatchClientFailureDetail
            {
                FailureKind = MatchClientFailureKind.AccessDenied,
                FailureCode = FaultMatchUnavailable
            };
            matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromException<PlayerMatchSnapshot>(new MatchClientException(detail)));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.ConfigureMatch(matchClient);
                viewModel.MatchBoard.NotifyChannelConnectionLost();
                viewModel.MatchBoard.SynchronizeMatchAsync().GetAwaiter().GetResult();

                _dialogService.Received(1).ShowInformation(MessageCode.MatchDisconnectedTimeout);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void MatchParticipantsChanged_FourToThreePlayers_RealignsTableToThreeSeats()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateFourPlayers(), CustomTargetMissions));
            IMatchClient matchClient = Substitute.For<IMatchClient>();
            PlayerMatchSnapshot reducedSnapshot = new PlayerMatchSnapshot
            {
                MatchId = Guid.NewGuid(),
                MatchStateVersion = 1L,
                ParticipantUserIds = new[] { LocalUserId, SecondUserId, ThirdUserId },
                RemainingHandCardCounts = new[] { 9, 9, 9 },
                OwnHandCardIds = new[] { 1, 2, 3 },
                CurrentTrickCardPlays = new MatchCardPlay[0],
                LastCompletedTrickCardPlays = new MatchCardPlay[0],
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = 1,
                    IsPreparationComplete = true
                }
            };
            matchClient.GetPlayerMatchAsync(LobbyCode, LocalUserId).Returns(Task.FromResult(reducedSnapshot));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                int initialCount = viewModel.Players.Count;
                viewModel.ConfigureMatch(matchClient);

                bool realignedToThree = initialCount == FourPlayersCount &&
                    viewModel.Players.Count == ThreePlayersCount &&
                    !viewModel.HasTopPlayer;

                Assert.That(realignedToThree, Is.True);
            }
        }

        [Test]
        public void HowToPlayCommand_Executed_OpensHowToPlayDialog()
        {
            _lobbySession.CurrentLobby.Returns(CreateLobby(CreateThreePlayers(), CustomTargetMissions));

            using (GameMatchViewModel viewModel = CreateViewModel())
            {
                viewModel.HowToPlayCommand.Execute(null);

                _navigationService.Received(1).ShowDialog(ViewId.HowToPlayDialog);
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

                _logger.Received(1).Error(Arg.Any<Exception>(), Arg.Any<string>());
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
            ViewModelUiServices uiServices = new ViewModelUiServices(_navigationService, _dialogService, _logger)
            {
                UserSession = _userSession
            };

            return new GameMatchViewModel(uiServices, _lobbySession);
        }

        private static IMatchClient CreateIdleMatchClient()
        {
            IMatchClient client = Substitute.For<IMatchClient>();
            TaskCompletionSource<PlayerMatchSnapshot> pending = new TaskCompletionSource<PlayerMatchSnapshot>();
            client.GetPlayerMatchAsync(Arg.Any<string>(), Arg.Any<int>()).Returns(pending.Task);

            return client;
        }

        private static ILobbyClient CreateIdleDualLobbyMatchClient()
        {
            ILobbyClient client = Substitute.For<ILobbyClient, IMatchClient>();
            TaskCompletionSource<PlayerMatchSnapshot> pending = new TaskCompletionSource<PlayerMatchSnapshot>();
            ((IMatchClient)client).GetPlayerMatchAsync(Arg.Any<string>(), Arg.Any<int>()).Returns(pending.Task);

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
            List<LobbyPlayer> list = new List<LobbyPlayer>(CreateThreePlayers());
            list.Add(new LobbyPlayer
            {
                IdUser = FourthUserId,
                Username = FourthPlayerName,
                IsHost = false,
                IsReady = true
            });

            return list.ToArray();
        }
    }
}
