using System;
using System.Globalization;
using System.IO;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;
using Application;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Host.DependencyInjection;
using Host.Gameplay;
using Infrastructure.Email;
using Infrastructure.Gameplay;
using Infrastructure.Moderation;
using Persistence.Repository;
using Services.Security;
using Services.Services;
using TrickTakingMissions.Logging;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Host
{
    /// <summary>
    /// Host console application entry point and Composition Root for the WCF game server.
    /// </summary>
    internal static class Program
    {
        private const int Port = 8090;
        private const string ServerCultureName = "en-US";
        private const int StartupFailureExitCode = 1;
        private const string LogsDirectoryName = "Logs";
        private const string ServerLogFileName = "ServerTrickTakingMissions.log";
        private const string ModerationCatalogBackupsDirectoryName = "ModerationCatalogBackups";
        private const string ValidatedCatalogFileName = "ValidatedCatalog.xml";
        private const string ModerationCatalogsDirectoryName = "ModerationCatalogs";
        private const string ServerRunningBanner = "TrickTakingMissions Server is running.";
        private const string UserLoginEndpointBanner = "TCP Endpoint: net.tcp://localhost:8090/UserLoginService";
        private const string LobbyEndpointBanner = "TCP Endpoint: net.tcp://localhost:8090/LobbyService";
        private const string AccountManagementEndpointBanner =
            "TCP Endpoint: net.tcp://localhost:8090/AccountManagementService";
        private const string FriendshipEndpointBanner = "TCP Endpoint: net.tcp://localhost:8090/FriendshipService";
        private const string FriendsRequestEndpointBanner =
            "TCP Endpoint: net.tcp://localhost:8090/FriendsRequestService";
        private const string ExitPromptMessage = "Press [Enter] to terminate the server.";
        private const string ServerStartedTemplate =
            "TrickTakingMissions server started and is listening on TCP port {Port}.";
        private const string ServerStoppedTemplate =
            "TrickTakingMissions server stopped cleanly on TCP port {Port}.";
        private const string TimeoutFatalTemplate =
            "Server host operation timed out on TCP port {Port}.";
        private const string CommunicationFatalTemplate =
            "WCF communication failure occurred on TCP port {Port}.";
        private const string InvalidOperationFatalTemplate =
            "Invalid service configuration prevented server startup on TCP port {Port}.";

        /// <summary>
        /// Defines the entry point of the server application, assembling dependencies and hosting WCF services.
        /// </summary>
        private static void Main()
        {
            CultureInfo serverCulture = CultureInfo.GetCultureInfo(ServerCultureName);
            CultureInfo.DefaultThreadCurrentCulture = serverCulture;
            CultureInfo.DefaultThreadCurrentUICulture = serverCulture;

            ServiceHost credentialHost = null;
            ServiceHost playerProfileHost = null;
            ServiceHost profileImageHost = null;
            ServiceHost loginHost = null;
            ServiceHost lobbyHost = null;
            ServiceHost accountManagementHost = null;
            ServiceHost friendshipHost = null;
            ServiceHost friendsRequestHost = null;

            string logsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LogsDirectoryName);
            Log4NetConfigurator.Configure(logsDirectory, ServerLogFileName);
            ILoggerFactory loggerFactory = new LoggerFactory();
            ILoggerService hostLogger = loggerFactory.CreateLogger(typeof(Program));

            try
            {
                IAccountDeletionRepository accountDeletionRepository = new AccountDeletionRepository();
                IUserRepository userRepository = new UserRepository(
                    loggerFactory.CreateLogger<UserRepository>(), accountDeletionRepository);
                IExperienceRepository experienceRepository = new ExperienceRepository(
                    loggerFactory.CreateLogger<ExperienceRepository>());
                IFriendshipRepository friendshipRepository = new FriendshipRepository(
                    loggerFactory.CreateLogger<FriendshipRepository>());
                IFriendshipUseCase friendshipUseCase = new FriendshipUseCase(
                    friendshipRepository,
                    userRepository,
                    loggerFactory.CreateLogger<FriendshipUseCase>());

                var chatInfractionRepository = new ChatInfractionRepository(
                    loggerFactory.CreateLogger<ChatInfractionRepository>());
                var credentialChallenges = new MemoryAccountCredentialChallengeStore();
                var accountAccessPolicy = new AccountAccessPolicy(
                    new AccountAccessDependencyContext
                    {
                        AccountSessionRegistry = new AuthenticatedAccountSessionRegistry(),
                        UserRepository = userRepository,
                        AccountOperations = credentialChallenges,
                        ChatInfractionRepository = chatInfractionRepository,
                        SystemClock = new SystemClock()
                    },
                    loggerFactory.CreateLogger<AccountAccessPolicy>());
                var catalogBackup = new ChatModerationCatalogBackup(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ModerationCatalogsDirectoryName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                        ModerationCatalogBackupsDirectoryName, ValidatedCatalogFileName));
                ChatModerationStartup moderationStartup = new ChatModerationStartup(
                    catalogBackup,
                    loggerFactory.CreateLogger<ChatModerationStartup>());
                ChatModerationPreparation moderationPreparation = moderationStartup.PrepareChatModeration();
                var lobbyChatMessageUseCase = new LobbyChatMessageUseCase(
                    moderationPreparation,
                    chatInfractionRepository,
                    loggerFactory.CreateLogger<LobbyChatMessageUseCase>());
                credentialHost = AccountCredentialHosting.Create(new AccountCredentialHostingContext
                {
                    AccountAccess = accountAccessPolicy,
                    Challenges = credentialChallenges
                }, loggerFactory);
                playerProfileHost = PlayerProfileHosting.Create(accountAccessPolicy, experienceRepository,
                    loggerFactory);
                profileImageHost = ProfileImageHosting.Create(accountAccessPolicy, loggerFactory);
                loginHost = CreateUserLoginServiceHost(userRepository, accountAccessPolicy, loggerFactory);
                var lobbyContext = new LobbyHostingContext
                {
                    UserRepository = userRepository,
                    ExperienceRepository = experienceRepository,
                    ChatMessageUseCase = lobbyChatMessageUseCase,
                    AccountAccessPolicy = accountAccessPolicy,
                    LoggerFactory = loggerFactory,
                    AccountOperations = credentialChallenges
                };
                lobbyHost = CreateLobbyServiceHost(lobbyContext);
                accountManagementHost = CreateAccountManagementServiceHost(new AccountDeletionDependencyContext
                {
                    AccountAccess = accountAccessPolicy,
                    Challenges = credentialChallenges,
                    Repository = accountDeletionRepository,
                    Participation = lobbyContext.Participation,
                    Publisher = new AccountDeletionPublisher(loggerFactory.CreateLogger<AccountDeletionPublisher>()),
                    ProfileImages = ProfileImageHosting.CreateStorage(loggerFactory)
                }, userRepository, loggerFactory);
                friendshipHost = CreateFriendshipServiceHost(friendshipUseCase, loggerFactory);
                friendsRequestHost = CreateFriendsRequestServiceHost(friendshipUseCase, loggerFactory);

                credentialHost.Open();
                playerProfileHost.Open();
                profileImageHost.Open();
                loginHost.Open();
                lobbyHost.Open();
                accountManagementHost.Open();
                friendshipHost.Open();
                friendsRequestHost.Open();

                hostLogger.Information(ServerStartedTemplate, Port);

                Console.WriteLine(ServerRunningBanner);
                Console.WriteLine(UserLoginEndpointBanner);
                Console.WriteLine(LobbyEndpointBanner);
                Console.WriteLine(AccountManagementEndpointBanner);
                Console.WriteLine(FriendshipEndpointBanner);
                Console.WriteLine(FriendsRequestEndpointBanner);
                Console.WriteLine(ExitPromptMessage);
                Console.ReadLine();

                credentialHost.Close();
                playerProfileHost.Close();
                profileImageHost.Close();
                friendsRequestHost.Close();
                friendshipHost.Close();
                accountManagementHost.Close();
                lobbyHost.Close();
                loginHost.Close();

                hostLogger.Information(ServerStoppedTemplate, Port);
            }
            catch (TimeoutException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal(ex, TimeoutFatalTemplate, Port);
            }
            catch (CommunicationException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal(ex, CommunicationFatalTemplate, Port);
            }
            catch (InvalidOperationException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal(ex, InvalidOperationFatalTemplate, Port);
            }
            catch (System.Configuration.ConfigurationErrorsException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal("Server startup infrastructure failed with {ExceptionType}.", ex.GetType().Name);
            }
            catch (IOException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal("Server startup infrastructure failed with {ExceptionType}.", ex.GetType().Name);
            }
            catch (UnauthorizedAccessException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal("Server startup infrastructure failed with {ExceptionType}.", ex.GetType().Name);
            }
            catch (System.Security.Cryptography.CryptographicException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal("Server startup infrastructure failed with {ExceptionType}.", ex.GetType().Name);
            }
            catch (System.Security.SecurityException ex)
            {
                Environment.ExitCode = StartupFailureExitCode;
                hostLogger.Fatal("Server startup infrastructure failed with {ExceptionType}.", ex.GetType().Name);
            }
            finally
            {
                credentialHost?.Abort();
                playerProfileHost?.Abort();
                profileImageHost?.Abort();
                friendsRequestHost?.Abort();
                friendshipHost?.Abort();
                accountManagementHost?.Abort();
                lobbyHost?.Abort();
                loginHost?.Abort();
            }
        }

        private static ServiceHost CreateUserLoginServiceHost(IUserRepository userRepository,
            IAccountAccessPolicy accountAccessPolicy, ILoggerFactory loggerFactory)
        {
            var loginDependencies = new UserLoginDependencyContext
            {
                UserRepository = userRepository,
                CredentialRepository = new AccountCredentialRepository(
                    loggerFactory.CreateLogger<AccountCredentialRepository>()),
                AccountAccessPolicy = accountAccessPolicy,
                SystemClock = new SystemClock()
            };
            IUserLoginUseCase userLoginUseCase = new UserLoginUseCase(
                loginDependencies,
                loggerFactory.CreateLogger<UserLoginUseCase>());
            ILoggerService userLoginServiceLogger = loggerFactory.CreateLogger<UserLoginService>();
            var instanceProvider = new FuncInstanceProvider<UserLoginService>(
                () => new UserLoginService(userLoginUseCase, userLoginServiceLogger));
            IServiceBehavior injectionBehavior = new DependencyInjectionServiceBehavior(instanceProvider);

            ServiceHost serviceHost = new ServiceHost(typeof(UserLoginService));
            serviceHost.Description.Behaviors.Add(injectionBehavior);
            return serviceHost;
        }

        private static ServiceHost CreateLobbyServiceHost(LobbyHostingContext context)
        {
            IUserRepository userRepository = context.UserRepository;
            ILobbyChatMessageUseCase lobbyChatMessageUseCase = context.ChatMessageUseCase;
            IAccountAccessPolicy accountAccessPolicy = context.AccountAccessPolicy;
            ILoggerFactory loggerFactory = context.LoggerFactory;
            var matchUseCase = new MatchUseCase(new InMemoryMatchStateStore(), new SecureMissionDeckDealer(),
                new MatchExecutionDependencyContext
                {
                    Logger = loggerFactory.CreateLogger<MatchUseCase>(),
                    MatchClock = new MonotonicMatchClock(),
                    ParticipantPresence = new LobbyMatchPresence(loggerFactory.CreateLogger<LobbyMatchPresence>()),
                    ExperienceRepository = context.ExperienceRepository
                });
            var lobbyUseCase = new LobbyUseCase(
                new LobbyUseCaseDependencyContext
                {
                    UserRepository = userRepository,
                    AccountOperations = context.AccountOperations,
                    LobbyHostSelection = new LobbyHostSelection(),
                    MatchUseCase = matchUseCase,
                    LobbyCodeGenerator = new RandomLobbyCodeGenerator()
                },
                loggerFactory.CreateLogger<LobbyUseCase>());
            context.Participation = lobbyUseCase;
            ILoggerService lobbyServiceLogger = loggerFactory.CreateLogger<LobbyService>();
            var instanceProvider = new FuncInstanceProvider<LobbyService>(
                () => new LobbyService(lobbyUseCase, lobbyChatMessageUseCase, accountAccessPolicy, lobbyServiceLogger));
            IServiceBehavior injectionBehavior = new DependencyInjectionServiceBehavior(instanceProvider);

            ServiceHost serviceHost = new ServiceHost(typeof(LobbyService));
            serviceHost.Description.Behaviors.Add(injectionBehavior);
            var schedulerLobbyService = new LobbyService(lobbyUseCase, lobbyChatMessageUseCase, accountAccessPolicy,
                lobbyServiceLogger);
            var scheduler = new MissionTransitionScheduler(matchUseCase,
                schedulerLobbyService,
                loggerFactory.CreateLogger<MissionTransitionScheduler>());
            var presenceMonitor = new MatchPresenceMonitorScheduler(matchUseCase,
                schedulerLobbyService,
                loggerFactory.CreateLogger<MatchPresenceMonitorScheduler>());
            serviceHost.Opened += scheduler.OnHostOpened;
            serviceHost.Closing += scheduler.OnHostStopped;
            serviceHost.Faulted += scheduler.OnHostStopped;
            serviceHost.Opened += presenceMonitor.OnHostOpened;
            serviceHost.Closing += presenceMonitor.OnHostStopped;
            serviceHost.Faulted += presenceMonitor.OnHostStopped;
            return serviceHost;
        }

        private static ServiceHost CreateAccountManagementServiceHost(
            AccountDeletionDependencyContext deletionDependencies, IUserRepository userRepository,
            ILoggerFactory loggerFactory)
        {
            var blockedAccountEmailRepository = new BlockedAccountEmailRepository(
                loggerFactory.CreateLogger<BlockedAccountEmailRepository>());
            var accountManagementUseCase = new AccountManagementUseCase(
                new AccountManagementDependencyContext
                {
                    UserRepository = userRepository,
                    BlockedAccountEmailRepository = blockedAccountEmailRepository,
                    SystemClock = new SystemClock()
                },
                loggerFactory.CreateLogger<AccountManagementUseCase>());
            ILoggerService accountManagementServiceLogger = loggerFactory.CreateLogger<AccountManagementService>();
            var instanceProvider = new FuncInstanceProvider<AccountManagementService>(
                () => new AccountManagementService(accountManagementUseCase, accountManagementServiceLogger,
                    new AccountDeletionUseCase(deletionDependencies, accountManagementServiceLogger)));
            IServiceBehavior injectionBehavior = new DependencyInjectionServiceBehavior(instanceProvider);

            ServiceHost serviceHost = new ServiceHost(typeof(AccountManagementService));
            serviceHost.Description.Behaviors.Add(injectionBehavior);
            return serviceHost;
        }

        private static ServiceHost CreateFriendshipServiceHost(IFriendshipUseCase friendshipUseCase,
            ILoggerFactory loggerFactory)
        {
            ILoggerService friendshipServiceLogger = loggerFactory.CreateLogger<FriendshipService>();
            var instanceProvider = new FuncInstanceProvider<FriendshipService>(
                () => new FriendshipService(friendshipUseCase, friendshipServiceLogger));
            IServiceBehavior injectionBehavior = new DependencyInjectionServiceBehavior(instanceProvider);

            ServiceHost serviceHost = new ServiceHost(typeof(FriendshipService));
            serviceHost.Description.Behaviors.Add(injectionBehavior);
            return serviceHost;
        }

        private static ServiceHost CreateFriendsRequestServiceHost(IFriendshipUseCase friendshipUseCase,
            ILoggerFactory loggerFactory)
        {
            ILoggerService friendsRequestServiceLogger = loggerFactory.CreateLogger<FriendsRequestService>();
            var instanceProvider = new FuncInstanceProvider<FriendsRequestService>(
                () => new FriendsRequestService(friendshipUseCase, friendsRequestServiceLogger));
            IServiceBehavior injectionBehavior = new DependencyInjectionServiceBehavior(instanceProvider);

            ServiceHost serviceHost = new ServiceHost(typeof(FriendsRequestService));
            serviceHost.Description.Behaviors.Add(injectionBehavior);
            return serviceHost;
        }
    }
}
