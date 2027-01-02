using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using View.Controls;
using View.Services;
using View.Views;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace View.Composition
{
    /// <summary>
    /// Centralizes client dependency wiring so view code-behind files remain decoupled from Model types.
    /// </summary>
    internal sealed class ClientCompositionRoot
    {
        private const int DefaultGuestViewerUserId = 0;

        private readonly ILoggerFactory _loggerFactory;
        private AccountSessionInvalidationCoordinator _sessionInvalidation;
        private readonly IProfileImageCache _profileImageCache;
        private readonly IGameNoticePresenter _gameNoticePresenter;
        private readonly IDialogService _dialogService;
        private readonly IAccountCredentialDialogService _credentialDialogService;
        private readonly IPlayerProfileNavigation _profileNavigation;
        private readonly WpfNavigationService _navigationService;

        public ClientCompositionRoot(ILoggerFactory loggerFactory, IProfileImageCache profileImageCache)
        {
            _loggerFactory = loggerFactory;
            _profileImageCache = profileImageCache;
            _gameNoticePresenter = new GameNoticePresenter();
            _dialogService = new WpfDialogService(_loggerFactory.CreateLogger<WpfDialogService>(),
                _gameNoticePresenter);
            _credentialDialogService = new WpfAccountCredentialDialogService(CreateAccountCredentialServices);
            _profileNavigation = new WpfPlayerProfileNavigation(CreatePublicProfileWindowByUserId,
                CreateLoadedPublicProfileWindow);
            _navigationService = new WpfNavigationService(CreatePageFactories(), CreateDialogFactories(),
                _loggerFactory.CreateLogger<WpfNavigationService>());
        }

        public MainWindow CreateMainWindow()
        {
            MainWindowViewModel viewModel = new MainWindowViewModel(_loggerFactory.CreateLogger<MainWindowViewModel>(),
                LobbySession.Current, UserSession.Current);
            var window = new MainWindow(viewModel, CreateHomeScreenPage(), _loggerFactory.CreateLogger<MainWindow>());
            window.Loaded += OnMainWindowLoaded;
            window.Closed += OnMainWindowClosed;
            return window;
        }

        private void OnMainWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (_sessionInvalidation == null)
            {
                _sessionInvalidation = new AccountSessionInvalidationCoordinator(
                    CreateUiServices<AccountSessionInvalidationCoordinator>(false), FriendshipSession.Current,
                    LobbySession.Current);
            }
        }

        private void OnMainWindowClosed(object sender, EventArgs e)
        {
            _sessionInvalidation?.Dispose();
        }

        private Page CreateHomeScreenPage()
        {
            HomeScreenViewModel viewModel = new HomeScreenViewModel(CreateUiServices<HomeScreenViewModel>(false),
                new GuestSessionClient(_loggerFactory.CreateLogger<GuestSessionClient>()));
            return new HomeScreenPage(viewModel);
        }

        private Page CreateRecoverPasswordPage(AccountEmailChallengeContext context)
        {
            RecoverPasswordViewModel viewModel = new RecoverPasswordViewModel(CreateAccountCredentialServices(),
                context);
            bool hasCreatedPage = false;
            try
            {
                Page page = AccountCredentialPresentationBoundary.Execute(() => new RecoverPasswordPage(viewModel));
                hasCreatedPage = true;
                return page;
            }
            finally
            {
                if (!hasCreatedPage)
                {
                    viewModel.Dispose();
                }
            }
        }

        private PlayerProfileWindow CreatePublicProfileWindowByUserId(int profileOwnerUserId)
        {
            return CreatePublicProfileWindow(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = profileOwnerUserId
            });
        }

        private PlayerProfileWindow CreateLoadedPublicProfileWindow(PublicPlayerProfileDetails profile)
        {
            PlayerProfileWindow window = CreatePublicProfileWindow(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = profile.ProfileOwnerUserId
            });
            ((PlayerProfileViewModel)window.DataContext).ApplyPublicProfile(new PlayerProfileClientResult
            {
                PublicProfile = profile
            });
            return window;
        }

        private PlayerProfileWindow CreatePublicProfileWindow(PublicPlayerProfileLookup profileLookup)
        {
            UserSessionData viewer = UserSession.Current.CurrentUser;
            profileLookup.AccountSessionToken = viewer?.AccountSessionToken;
            profileLookup.GuestViewerUserId = viewer?.IdUser ?? DefaultGuestViewerUserId;
            profileLookup.GuestSessionToken = viewer?.GuestSessionToken;
            profileLookup.LobbyCode = LobbySession.Current.CurrentLobby?.LobbyCode;
            IPlayerProfileClient profileClient = CreatePlayerProfileClient();
            PlayerProfileViewModel viewModel = new PlayerProfileViewModel(profileClient, _profileImageCache,
                profileLookup);
            viewModel.ConfigureDialogService(_dialogService);
            viewModel.ObserveAccountAvailability(FriendshipSession.Current,
                _loggerFactory.CreateLogger<AccountAvailabilitySubscription>());
            return new PlayerProfileWindow(viewModel);
        }

        private FriendsViewModel CreateFriendsViewModel()
        {
            return new FriendsViewModel(CreateUiServices<FriendsViewModel>(false), FriendshipSession.Current,
                LobbySession.Current);
        }

        private Dictionary<int, Func<Page>> CreatePageFactories()
        {
            return new Dictionary<int, Func<Page>>
            {
                { ViewId.HomeScreen, CreateHomeScreenPage },
                { ViewId.LoginPage, CreateLoginPage },
                { ViewId.RegisterPage, CreateRegisterPage },
                { ViewId.GameMenu, CreateGameMenuPage },
                { ViewId.Lobby, CreateLobbyPage },
                { ViewId.Profile, CreateProfilePage },
                { ViewId.RecoverPassword, CreateRecoverPasswordPage },
                { ViewId.SendFriendRequest, CreateSendFriendRequestPage },
                { ViewId.GameMatch, CreateGameMatchPage }
            };
        }

        private Dictionary<int, Func<Window>> CreateDialogFactories()
        {
            return new Dictionary<int, Func<Window>>
            {
                { ViewId.ForgotPasswordDialog, CreateForgotPasswordWindow },
                { ViewId.ChangePasswordDialog, CreateChangePasswordWindow },
                { ViewId.DeleteAccountDialog, CreateAccountDeletionWindow },
                { ViewId.EnterGameCodeDialog, CreateEnterGameCodeWindow },
                { ViewId.GameSettingsDialog, CreateGameSettingsWindow },
                { ViewId.HowToPlayDialog, () => new HowToPlayWindow(new HowToPlayViewModel()) },
                { ViewId.ManageFriendRequestDialog, CreateManageFriendRequestWindow },
                { ViewId.ScoreBoardDialog, CreateScoreBoardWindow },
                { ViewId.CardSkinsDialog, CreateCardSkinsWindow },
                { ViewId.SelectLanguageDialog, CreateSelectLanguageWindow }
            };
        }

        private Page CreateLoginPage()
        {
            LoginViewModelDependencyContext dependencies = new LoginViewModelDependencyContext
            {
                UiServices = CreateUiServices<LoginViewModel>(false),
                ChatModerationPresenter = CreateChatModerationPresenter(),
                AccountCredentials = CreateAccountCredentialServices(),
                AuthenticationClient = new AuthenticationClient(_loggerFactory.CreateLogger<AuthenticationClient>())
            };
            return new LoginPage(new LoginViewModel(dependencies));
        }

        private Page CreateRegisterPage()
        {
            RegisterViewModel viewModel = new RegisterViewModel(CreateUiServices<RegisterViewModel>(false),
                CreateAccountCredentialServices());
            return new RegisterPage(viewModel);
        }

        private Page CreateGameMenuPage()
        {
            GameMenuViewModel viewModel = new GameMenuViewModel(CreateUiServices<GameMenuViewModel>(false),
                LobbySession.Current, FriendshipSession.Current);
            viewModel.ConfigureProfileImages(_profileImageCache);
            var page = new GameMenuPage(viewModel);
            ShareFriendsPanelFactories(page);
            return page;
        }

        private Page CreateLobbyPage()
        {
            LobbyViewModel viewModel = new LobbyViewModel(CreateUiServices<LobbyViewModel>(true), LobbySession.Current,
                CreateChatModerationPresenter());
            viewModel.ConfigureProfileImages(_profileImageCache);
            var page = new LobbyPage(viewModel);
            ShareFriendsPanelFactories(page);
            return page;
        }

        private Page CreateProfilePage()
        {
            ProfileInteractionDependencyContext dependencies = new ProfileInteractionDependencyContext
            {
                AccountCredentials = CreateAccountCredentialServices(),
                ProfileImages = _profileImageCache,
                PlayerProfileClient = CreatePlayerProfileClient(),
                DialogService = _dialogService,
                LobbySession = LobbySession.Current
            };
            ProfileViewModel viewModel = new ProfileViewModel(CreateNavigationLogging<ProfileViewModel>(),
                new WpfProfileImagePicker(new LocalProfileImageReader()), dependencies);
            bool hasCreatedPage = false;
            try
            {
                var page = new ProfilePage(viewModel);
                hasCreatedPage = true;
                return page;
            }
            finally
            {
                if (!hasCreatedPage)
                {
                    viewModel.Deactivate();
                }
            }
        }

        private Page CreateRecoverPasswordPage()
        {
            AccountEmailChallengeContext context = new AccountEmailChallengeContext(new AccountCredentialResult(),
                string.Empty, false);
            return CreateRecoverPasswordPage(context);
        }

        private Window CreateForgotPasswordWindow()
        {
            ForgotPasswordViewModel viewModel = new ForgotPasswordViewModel(CreateAccountCredentialServices());
            return new ForgotPasswordWindow(viewModel, CreateRecoverPasswordPage);
        }

        private Window CreateAccountDeletionWindow()
        {
            var viewModel = new AccountDeletionViewModel(new AccountDeletionUiDependencyContext
            {
                Client = new AccountManagementClient(_loggerFactory.CreateLogger<AccountManagementClient>()),
                UserSession = UserSession.Current,
                FriendshipSession = FriendshipSession.Current,
                LobbySession = LobbySession.Current,
                Navigation = _navigationService,
                DialogService = _dialogService
            });
            return new AccountDeletionWindow(viewModel);
        }

        private Window CreateChangePasswordWindow()
        {
            ChangePasswordViewModel viewModel = new ChangePasswordViewModel(CreateAccountCredentialServices());
            return new ChangePasswordWindow(viewModel);
        }

        private Page CreateSendFriendRequestPage()
        {
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(
                CreateUiServices<SendFriendRequestViewModel>(false), FriendshipSession.Current);
            var page = new SendFriendRequestPage(viewModel);
            PlayerProfileAvatar.SetImageFactory(page, CreateProfileImageViewModel);
            return page;
        }

        private Page CreateGameMatchPage()
        {
            GameMatchViewModel viewModel = new GameMatchViewModel(CreateUiServices<GameMatchViewModel>(false),
                LobbySession.Current);
            viewModel.ConfigureProfileImages(_profileImageCache);
            viewModel.ConfigureMatch(LobbySession.Current.Client);
            viewModel.ConfigureCardSkins(CreatePlayerProfileClient());
            return new GameMatchPage(viewModel);
        }

        private Window CreateEnterGameCodeWindow()
        {
            EnterGameCodeViewModel viewModel = new EnterGameCodeViewModel(
                CreateUiServices<EnterGameCodeViewModel>(false), LobbySession.Current);
            return new EnterGameCodeWindow(viewModel);
        }

        private Window CreateGameSettingsWindow()
        {
            GameSettingsViewModel viewModel = new GameSettingsViewModel(CreateUiServices<GameSettingsViewModel>(false),
                LobbySession.Current);
            return new GameSettingsWindow(viewModel);
        }

        private Window CreateManageFriendRequestWindow()
        {
            ManageFriendRequestViewModel viewModel = new ManageFriendRequestViewModel(FriendshipSession.Current,
                CreateUiServices<ManageFriendRequestViewModel>(false));
            var window = new ManageFriendRequestWindow(viewModel);
            PlayerProfileAvatar.SetImageFactory(window, CreateProfileImageViewModel);
            return window;
        }

        private Window CreateScoreBoardWindow()
        {
            ScoreBoardViewModel viewModel = new ScoreBoardViewModel(CreatePlayerProfileClient(), _profileImageCache,
                _dialogService);
            return new ScoreBoardWindow(viewModel);
        }

        private Window CreateCardSkinsWindow()
        {
            return new CardSkinsWindow(new CardSkinsViewModel(CreatePlayerProfileClient(), UserSession.Current));
        }

        private Window CreateSelectLanguageWindow()
        {
            var languageService = new WpfLanguageService(_loggerFactory.CreateLogger<WpfLanguageService>());
            return new SelectLanguageWindow(new SelectLanguageViewModel(languageService));
        }

        private void ShareFriendsPanelFactories(Page page)
        {
            FriendsView.SetViewModelFactory(page, CreateFriendsViewModel);
            PlayerProfileAvatar.SetImageFactory(page, CreateProfileImageViewModel);
        }

        private ProfileImageViewModel CreateProfileImageViewModel(int profileOwnerUserId)
        {
            return new ProfileImageViewModel(profileOwnerUserId, _profileImageCache);
        }

        private AccountCredentialUiContext CreateAccountCredentialServices()
        {
            return new AccountCredentialUiContext
            {
                Client = new AccountCredentialClient(_loggerFactory.CreateLogger<AccountCredentialClient>()),
                Dialogs = _credentialDialogService,
                UserSession = UserSession.Current,
                GetCultureName = () => Properties.Settings.Default.LanguageCode,
                Logger = _loggerFactory.CreateLogger<AccountCredentialUiContext>()
            };
        }

        private IPlayerProfileClient CreatePlayerProfileClient()
        {
            return new PlayerProfileClient(_loggerFactory.CreateLogger<PlayerProfileClient>(),
                new PlayerProfileChannelFactory());
        }

        private PlayerProfileCommandGroup CreatePlayerProfileCommands(bool canGuestsAccessLobby)
        {
            return new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext
            {
                ProfileNavigation = _profileNavigation,
                DialogService = _dialogService,
                ProfileClient = CreatePlayerProfileClient(),
                UserSession = UserSession.Current,
                LobbySession = LobbySession.Current,
                AccountAvailability = FriendshipSession.Current,
                CanGuestsAccessLobby = canGuestsAccessLobby
            });
        }

        private IChatModerationPresenter CreateChatModerationPresenter()
        {
            return new ChatModerationPresenter(_loggerFactory.CreateLogger<ChatModerationPresenter>(),
                _gameNoticePresenter);
        }

        private ViewModelUiContext CreateUiServices<TCaller>(bool canGuestsAccessLobby)
        {
            return new ViewModelUiContext(_navigationService, _dialogService, _loggerFactory.CreateLogger<TCaller>())
            {
                UserSession = UserSession.Current,
                NetworkMonitor = NetworkConnectivityMonitor.Current,
                PlayerProfiles = CreatePlayerProfileCommands(canGuestsAccessLobby)
            };
        }

        private ViewModelNavigationLogging CreateNavigationLogging<TCaller>()
        {
            return new ViewModelNavigationLogging(_navigationService, _loggerFactory.CreateLogger<TCaller>())
            {
                UserSession = UserSession.Current,
                PlayerProfiles = CreatePlayerProfileCommands(true)
            };
        }
    }
}
