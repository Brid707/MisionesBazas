using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Controls;
using View.Views;
using ViewModel.Constants;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    [NonParallelizable]
    public sealed class TestsGameMatchPage
    {
        private const string LobbyCode = "SKN01";
        private const string GoldBackFileName = "Card_Back_Gold.png";
        private const int LocalUserId = 101;
        private const int LeftUserId = 102;
        private const int TopUserId = 103;
        private const int RightUserId = 104;
        private const int OwnAceCardId = 1;
        private const int OwnSpecialCardId = 40;
        private const int PlayedCardId = 14;
        private const int RemainingCardCount = 9;
        private const int WonTrickCount = 2;
        private const int WonCardImageCount = 3;
        private const int MaximumTrickCount = 9;
        private const int MissionTarget = 12;
        private const int InitialStateVersion = 1;
        private const int FirstTrickNumber = 1;
        private const int FirstMissionNumber = 1;
        private const int MissionAttemptId = 1;

        private GameMatchViewModel _viewModel;
        private GameMatchPage _matchPage;

        [SetUp]
        public void SetUp()
        {
            ApplicationThemes.Load();
            _viewModel = CreateMatchViewModel();
            _matchPage = new GameMatchPage(_viewModel);
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel.Dispose();
        }

        [Test]
        public void AssignMatchCardSkin_LocalPlayer_AppliesToOwnHand()
        {
            _viewModel.BottomPlayer.AssignMatchCardSkin(CardSkin.Diamond);

            using (new ElementHost(_matchPage))
            {
                Assert.That(ReadCardSkins(OwnAceCardId, OwnSpecialCardId),
                    Is.EqualTo(new[] { CardSkin.Diamond, CardSkin.Diamond }));
            }
        }

        [Test]
        public void AssignMatchCardSkin_CardAlreadyOnTable_UpdatesOnlyOwnerCard()
        {
            using (new ElementHost(_matchPage))
            {
                _viewModel.LeftPlayer.AssignMatchCardSkin(CardSkin.Bronze);

                Assert.That(ReadCardSkins(PlayedCardId, OwnAceCardId),
                    Is.EquivalentTo(new[] { CardSkin.Bronze, CardSkin.Default }));
            }
        }

        [Test]
        public void AssignMatchCardSkin_RivalSkin_UpdatesHiddenHandAndWonCards()
        {
            using (new ElementHost(_matchPage))
            {
                _viewModel.LeftPlayer.AssignMatchCardSkin(CardSkin.Gold);

                int goldBackCount = FindDescendants<Image>(_matchPage)
                    .Select(image => image.Source?.ToString() ?? string.Empty)
                    .Count(address => address.EndsWith(GoldBackFileName, StringComparison.Ordinal));

                Assert.That(goldBackCount, Is.EqualTo(RemainingCardCount + WonCardImageCount));
            }
        }

        private CardSkin[] ReadCardSkins(params int[] cardIds)
        {
            return FindDescendants<CardFaceView>(_matchPage)
                .Where(cardFace => cardFace.CardId.HasValue && cardIds.Contains(cardFace.CardId.Value))
                .Select(cardFace => cardFace.CardSkin).ToArray();
        }

        private static IEnumerable<T> FindDescendants<T>(DependencyObject parent) where T : DependencyObject
        {
            var descendants = new List<T>();
            for (int childIndex = 0; childIndex < VisualTreeHelper.GetChildrenCount(parent); childIndex++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, childIndex);
                if (child is T descendant)
                {
                    descendants.Add(descendant);
                }
                descendants.AddRange(FindDescendants<T>(child));
            }
            return descendants;
        }

        private static GameMatchViewModel CreateMatchViewModel()
        {
            int[] participantUserIds = { LocalUserId, LeftUserId, TopUserId, RightUserId };
            ILobbySession lobbySession = Substitute.For<ILobbySession>();
            lobbySession.CurrentLobby.Returns(new Lobby
            {
                LobbyCode = LobbyCode,
                HostUserId = LocalUserId,
                TargetMissionCount = MissionTarget,
                Players = Array.ConvertAll(participantUserIds, userId => new LobbyPlayer { IdUser = userId })
            });
            IUserSession userSession = Substitute.For<IUserSession>();
            userSession.EnsureActiveUserId().Returns(LocalUserId);
            INetworkConnectivityMonitor networkMonitor = Substitute.For<INetworkConnectivityMonitor>();
            networkMonitor.IsNetworkAvailable.Returns(true);
            var uiServices = new ViewModelUiContext(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), Substitute.For<ILoggerService>())
            {
                UserSession = userSession,
                NetworkMonitor = networkMonitor
            };
            ILobbyClient lobbyClient = Substitute.For<ILobbyClient>();
            lobbyClient.GetPlayerMatchAsync(LobbyCode, LocalUserId)
                .Returns(Task.FromResult(CreateSnapshot(participantUserIds)));
            var viewModel = new GameMatchViewModel(uiServices, lobbySession);
            viewModel.ConfigureMatch(lobbyClient);
            return viewModel;
        }

        private static PlayerMatchSnapshot CreateSnapshot(int[] participantUserIds)
        {
            return new PlayerMatchSnapshot
            {
                MatchId = Guid.NewGuid(),
                MatchStateVersion = InitialStateVersion,
                CurrentTrickNumber = FirstTrickNumber,
                MaximumMissionTrickCount = MaximumTrickCount,
                CurrentTurnPlayerUserId = LocalUserId,
                MissionCaptainUserId = LocalUserId,
                ParticipantUserIds = participantUserIds,
                RemainingHandCardCounts = Array.ConvertAll(participantUserIds, _ => RemainingCardCount),
                OwnHandCardIds = new[] { OwnAceCardId, OwnSpecialCardId },
                CurrentTrickCardPlays = new[]
                {
                    new MatchCardPlay { PlayerUserId = LeftUserId, CardId = PlayedCardId }
                },
                LastCompletedTrickCardPlays = new MatchCardPlay[0],
                CapturedCardsByPlayer = new[]
                {
                    new PlayerCapturedCardsSnapshot
                    {
                        PlayerUserId = LeftUserId,
                        WonTrickCount = WonTrickCount,
                        WonCardIds = new int[0]
                    }
                },
                MissionPreparation = new PlayerMissionPreparationSnapshot
                {
                    MissionAttemptId = MissionAttemptId,
                    MissionNumber = FirstMissionNumber,
                    IsPreparationComplete = true
                }
            };
        }
    }
}
