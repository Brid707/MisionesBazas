using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Model.AccountCredentialService;
using Model.PlayerProfileService;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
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
        private readonly IProfileImageCache _profileImageCache;
        private readonly IGameNoticePresenter _gameNoticePresenter;
        private readonly IDialogService _dialogService;
        private readonly WpfNavigationService _navigationService;

        public ClientCompositionRoot(ILoggerFactory loggerFactory, IProfileImageCache profileImageCache)
        {
            _loggerFactory = loggerFactory;
            _profileImageCache = profileImageCache;
            if (_profileImageCache is ProfileImageCache sharedImageCache)
            {
                sharedImageCache.ObserveAccountAvailability(FriendshipSession.Current);
            }
            _gameNoticePresenter = new GameNoticePresenter();
            _dialogService = new WpfDialogService(_loggerFactory.CreateLogger<WpfDialogService>(),
                _gameNoticePresenter);
            _navigationService = new WpfNavigationService(CreatePageFactories(), CreateDialogFactories(),
                _loggerFactory.CreateLogger<WpfNavigationService>());
            Current = this;
        }

        public static ClientCompositionRoot Current { get; private set; }

        public INavigationService NavigationService => _navigationService;

        public MainWindow CreateMainWindow()
        {
            MainWindowViewModel viewModel = new MainWindowViewModel(_loggerFactory.CreateLogger<MainWindowViewModel>(),
                LobbySession.Current, UserSession.Current);
            return new MainWindow(viewModel, CreateHomeScreenPage(), _loggerFactory.CreateLogger<MainWindow>());
        }

        private Page CreateHomeScreenPage()
        {
            HomeScreenViewModel viewModel = new HomeScreenViewModel(CreateUiServices<HomeScreenViewModel>(false),
                new GuestSessionClient(_loggerFactory.CreateLogger<GuestSessionClient>()));
            return new HomeScreenPage(viewModel);
        }

        public Page CreateRecoverPasswordPage(AccountEmailChallengeContext context)
        {
            RecoverPasswordViewModel viewModel = new RecoverPasswordViewModel(
                ClientLoggingRuntime.CreateAccountCredentialServices(), context);
            return new RecoverPasswordPage(viewModel);
        }

        public PlayerProfileWindow CreatePublicProfileWindowByUserId(int profileOwnerUserId)
        {
            return CreatePublicProfileWindow(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = profileOwnerUserId
            });
        }

        public PlayerProfileWindow CreateLoadedPublicProfileWindow(PublicPlayerProfileDetails profile)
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
            IPlayerProfileClient profileClient = ClientLoggingRuntime.CreatePlayerProfileClient();
            PlayerProfileViewModel viewModel = new PlayerProfileViewModel(profileClient, _profileImageCache,
                profileLookup);
            viewModel.ConfigureDialogService(_dialogService);
            viewModel.ObserveAccountAvailability(FriendshipSession.Current,
                _loggerFactory.CreateLogger<AccountAvailabilitySubscription>());
            return new PlayerProfileWindow(viewModel);
        }

        public FriendsViewModel CreateFriendsViewModel()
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
                { ViewId.SelectLanguageDialog, CreateSelectLanguageWindow }
            };
        }

        private Page CreateLoginPage()
        {
            LoginViewModelDependencyContext dependencies = new LoginViewModelDependencyContext
            {
                UiServices = CreateUiServices<LoginViewModel>(false),
                ChatModerationPresenter = CreateChatModerationPresenter(),
                AccountCredentials = ClientLoggingRuntime.CreateAccountCredentialServices(),
                AuthenticationClient = new AuthenticationClient(_loggerFactory.CreateLogger<AuthenticationClient>())
            };
            return new LoginPage(new LoginViewModel(dependencies));
        }

        private Page CreateRegisterPage()
        {
            RegisterViewModel viewModel = new RegisterViewModel(CreateUiServices<RegisterViewModel>(false),
                ClientLoggingRuntime.CreateAccountCredentialServices());
            return new RegisterPage(viewModel);
        }

        private Page CreateGameMenuPage()
        {
            GameMenuViewModel viewModel = new GameMenuViewModel(CreateUiServices<GameMenuViewModel>(false),
                LobbySession.Current, FriendshipSession.Current);
            viewModel.ConfigureProfileImages(_profileImageCache);
            return new GameMenuPage(viewModel);
        }

        private Page CreateLobbyPage()
        {
            LobbyViewModel viewModel = new LobbyViewModel(CreateUiServices<LobbyViewModel>(true), LobbySession.Current,
                CreateChatModerationPresenter());
            viewModel.ConfigureProfileImages(_profileImageCache);
            return new LobbyPage(viewModel);
        }

        private Page CreateProfilePage()
        {
            ProfileInteractionDependencyContext dependencies = new ProfileInteractionDependencyContext
            {
                AccountCredentials = ClientLoggingRuntime.CreateAccountCredentialServices(),
                ProfileImages = _profileImageCache,
                PlayerProfileClient = ClientLoggingRuntime.CreatePlayerProfileClient(),
                DialogService = _dialogService
            };
            ProfileViewModel viewModel = new ProfileViewModel(CreateNavigationLogging<ProfileViewModel>(),
                new WpfProfileImagePicker(new LocalProfileImageReader()), dependencies);
            return new ProfilePage(viewModel);
        }

        private Page CreateRecoverPasswordPage()
        {
            AccountEmailChallengeContext context = new AccountEmailChallengeContext(new AccountCredentialResult(),
                string.Empty, false);
            return CreateRecoverPasswordPage(context);
        }

        private Window CreateForgotPasswordWindow()
        {
            ForgotPasswordViewModel viewModel = new ForgotPasswordViewModel(
                ClientLoggingRuntime.CreateAccountCredentialServices());
            return new ForgotPasswordWindow(viewModel);
        }

        private Window CreateAccountDeletionWindow()
        {
            var viewModel = new AccountDeletionViewModel(new AccountDeletionUiDependencyContext
            {
                Client = new AccountManagementClient(_loggerFactory.CreateLogger<AccountManagementClient>()),
                UserSession = UserSession.Current,
                FriendshipSession = FriendshipSession.Current,
                Navigation = _navigationService,
                DialogService = _dialogService
            });
            return new AccountDeletionWindow(viewModel);
        }

        private Window CreateChangePasswordWindow()
        {
            ChangePasswordViewModel viewModel = new ChangePasswordViewModel(
                ClientLoggingRuntime.CreateAccountCredentialServices());
            return new ChangePasswordWindow(viewModel);
        }

        private Page CreateSendFriendRequestPage()
        {
            SendFriendRequestViewModel viewModel = new SendFriendRequestViewModel(
                CreateUiServices<SendFriendRequestViewModel>(false), FriendshipSession.Current);
            return new SendFriendRequestPage(viewModel);
        }

        private Page CreateGameMatchPage()
        {
            GameMatchViewModel viewModel = new GameMatchViewModel(CreateUiServices<GameMatchViewModel>(false),
                LobbySession.Current);
            viewModel.ConfigureProfileImages(_profileImageCache);
            viewModel.ConfigureMatch(LobbySession.Current.Client);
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
            return new ManageFriendRequestWindow(viewModel);
        }

        private Window CreateScoreBoardWindow()
        {
            ScoreBoardViewModel viewModel = new ScoreBoardViewModel(ClientLoggingRuntime.CreatePlayerProfileClient(),
                _profileImageCache, _dialogService);
            return new ScoreBoardWindow(viewModel);
        }

        private Window CreateSelectLanguageWindow()
        {
            var languageService = new WpfLanguageService(_loggerFactory.CreateLogger<WpfLanguageService>());
            return new SelectLanguageWindow(new SelectLanguageViewModel(languageService));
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
                PlayerProfiles = ClientLoggingRuntime.CreatePlayerProfileCommands(canGuestsAccessLobby)
            };
        }

        private ViewModelNavigationLogging CreateNavigationLogging<TCaller>()
        {
            return new ViewModelNavigationLogging(_navigationService, _loggerFactory.CreateLogger<TCaller>())
            {
                UserSession = UserSession.Current,
                PlayerProfiles = ClientLoggingRuntime.CreatePlayerProfileCommands(true)
            };
        }
    }
}
