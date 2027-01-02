using System;
using System.Globalization;
using System.IO;
using System.ServiceModel;
using Application;
using Application.Models;
using Application.Models.Friendship;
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
        private const string InfrastructureFatalTemplate =
            "Server startup infrastructure failed with {ExceptionType}.";

        /// <summary>
        /// Defines the entry point of the server application, assembling dependencies and hosting WCF services.
        /// </summary>
        private static void Main()
        {
            CultureInfo serverCulture = CultureInfo.GetCultureInfo(ServerCultureName);
            CultureInfo.DefaultThreadCurrentCulture = serverCulture;
            CultureInfo.DefaultThreadCurrentUICulture = serverCulture;

            string logsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LogsDirectoryName);
            Log4NetConfigurator.Configure(logsDirectory, ServerLogFileName);
            ILoggerFactory loggerFactory = new LoggerFactory();
            ILoggerService hostLogger = loggerFactory.CreateLogger(typeof(Program));

            var databaseRecoveryMonitor = new DatabaseRecoveryMonitor(
                loggerFactory.CreateLogger<DatabaseRecoveryMonitor>());
            var serviceHosts = new ServiceHostGroup();
            try
            {
                AddServiceHosts(serviceHosts, databaseRecoveryMonitor, loggerFactory);
                serviceHosts.OpenAll();
                LogServerStarted(hostLogger);
                Console.ReadLine();

                serviceHosts.CloseAll();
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
                RecordStartupInfrastructureFailure(hostLogger, ex);
            }
            catch (IOException ex)
            {
                RecordStartupInfrastructureFailure(hostLogger, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                RecordStartupInfrastructureFailure(hostLogger, ex);
            }
            catch (System.Security.Cryptography.CryptographicException ex)
            {
                RecordStartupInfrastructureFailure(hostLogger, ex);
            }
            catch (System.Security.SecurityException ex)
            {
                RecordStartupInfrastructureFailure(hostLogger, ex);
            }
            finally
            {
                serviceHosts.AbortAll();
                databaseRecoveryMonitor.Dispose();
            }
        }

        private static void LogServerStarted(ILoggerService hostLogger)
        {
            hostLogger.Information(ServerStartedTemplate, Port);
            hostLogger.Information(UserLoginEndpointBanner);
            hostLogger.Information(LobbyEndpointBanner);
            hostLogger.Information(AccountManagementEndpointBanner);
            hostLogger.Information(FriendshipEndpointBanner);
            hostLogger.Information(FriendsRequestEndpointBanner);
            hostLogger.Information(ExitPromptMessage);
        }

        private static void RecordStartupInfrastructureFailure(ILoggerService hostLogger, Exception failure)
        {
            Environment.ExitCode = StartupFailureExitCode;
            hostLogger.Fatal(InfrastructureFatalTemplate, failure.GetType().Name);
        }

        private static void AddServiceHosts(ServiceHostGroup serviceHosts,
            IDatabaseRecoveryMonitor databaseRecoveryMonitor, ILoggerFactory loggerFactory)
        {
            IAccountDeletionRepository accountDeletionRepository = new AccountDeletionRepository();
            IUserRepository userRepository = new UserRepository(loggerFactory.CreateLogger<UserRepository>(),
                accountDeletionRepository, databaseRecoveryMonitor);
            var experienceRepository = new DeferredExperienceRepository(new DeferredExperienceDependencyContext
            {
                ExperienceRepository = new ExperienceRepository(loggerFactory.CreateLogger<ExperienceRepository>(),
                    databaseRecoveryMonitor),
                DatabaseRecoveryMonitor = databaseRecoveryMonitor
            }, loggerFactory.CreateLogger<DeferredExperienceRepository>());
            var chatInfractionRepository = new ChatInfractionRepository(
                loggerFactory.CreateLogger<ChatInfractionRepository>(), databaseRecoveryMonitor);
            var credentialChallenges = new MemoryAccountCredentialChallengeStore();
            var accountSessions = new AuthenticatedAccountSessionRegistry();
            var lastKnownAccountData = new LastKnownAccountDataRegistry();
            var accountAccessPolicy = new AccountAccessPolicy(new AccountAccessDependencyContext
            {
                AccountSessionRegistry = accountSessions,
                UserRepository = userRepository,
                AccountOperations = credentialChallenges,
                ChatInfractionRepository = chatInfractionRepository,
                SystemClock = new SystemClock()
            }, loggerFactory.CreateLogger<AccountAccessPolicy>());
            var guestCredentialRegistry = new GuestParticipantCredentialRegistry(new SystemClock());
            var matchClock = new MonotonicMatchClock();
            var connectionRegistry = new LobbyConnectionRegistry(matchClock);
            ILobbyChatMessageUseCase lobbyChatMessageUseCase = CreateLobbyChatMessageUseCase(chatInfractionRepository,
                loggerFactory);

            serviceHosts.Add(AccountCredentialHosting.Create(new AccountCredentialHostingContext
            {
                AccountAccess = accountAccessPolicy,
                Challenges = credentialChallenges,
                DatabaseRecoveryMonitor = databaseRecoveryMonitor
            }, loggerFactory));
            serviceHosts.Add(ProfileImageHosting.Create(new ProfileImageHostingContext
            {
                AccountAccessPolicy = accountAccessPolicy,
                DatabaseRecoveryMonitor = databaseRecoveryMonitor,
                LastKnownAccountData = lastKnownAccountData
            }, loggerFactory));
            IUserLoginUseCase userLoginUseCase = new UserLoginUseCase(new UserLoginDependencyContext
            {
                UserRepository = userRepository,
                CredentialRepository = new AccountCredentialRepository(
                    loggerFactory.CreateLogger<AccountCredentialRepository>(), databaseRecoveryMonitor),
                AccountAccessPolicy = accountAccessPolicy,
                SystemClock = new SystemClock()
            }, loggerFactory.CreateLogger<UserLoginUseCase>());
            serviceHosts.Add(CreateUserLoginServiceHost(userLoginUseCase, guestCredentialRegistry, loggerFactory));
            var lobbyContext = new LobbyHostingContext
            {
                AccountSessions = accountSessions,
                ExperienceRepository = experienceRepository,
                ChatMessageUseCase = lobbyChatMessageUseCase,
                AccountAccessPolicy = accountAccessPolicy,
                GuestCredentialRegistry = guestCredentialRegistry,
                ConnectionRegistry = connectionRegistry,
                MatchClock = matchClock,
                LoggerFactory = loggerFactory,
                AccountOperations = credentialChallenges
            };
            ServiceHost lobbyServiceHost = CreateLobbyServiceHost(lobbyContext);
            lobbyServiceHost.Closed += experienceRepository.OnHostStopped;
            serviceHosts.Add(lobbyServiceHost);
            serviceHosts.Add(PlayerProfileHosting.Create(new PlayerProfileHostingContext
            {
                AccountAccessPolicy = accountAccessPolicy,
                ExperienceRepository = experienceRepository,
                AccountOperations = credentialChallenges,
                Participation = lobbyContext.Participation,
                GuestCredentialRegistry = guestCredentialRegistry,
                CallbackRegistry = connectionRegistry,
                DatabaseRecoveryMonitor = databaseRecoveryMonitor,
                LastKnownAccountData = lastKnownAccountData
            }, loggerFactory));
            var notificationDispatcher = new FriendshipNotificationDispatcher(
                loggerFactory.CreateLogger<FriendshipNotificationDispatcher>());
            serviceHosts.Add(CreateAccountManagementServiceHost(new AccountDeletionDependencyContext
            {
                AccountAccess = accountAccessPolicy,
                Challenges = credentialChallenges,
                Repository = accountDeletionRepository,
                Participation = lobbyContext.Participation,
                Publisher = new AccountDeletionPublisher(notificationDispatcher),
                ProfileImages = ProfileImageHosting.CreateStorage(loggerFactory),
                LastKnownAccountData = lastKnownAccountData
            }, new AccountManagementDependencyContext
            {
                UserRepository = userRepository,
                BlockedAccountEmailRepository = new BlockedAccountEmailRepository(
                    loggerFactory.CreateLogger<BlockedAccountEmailRepository>(), databaseRecoveryMonitor),
                SystemClock = new SystemClock()
            }, loggerFactory));
            AddSocialServiceHosts(serviceHosts, new SocialHostingContext
            {
                UserRepository = userRepository,
                AccountAccessPolicy = accountAccessPolicy,
                NotificationDispatcher = notificationDispatcher,
                DatabaseRecoveryMonitor = databaseRecoveryMonitor,
                LastKnownAccountData = lastKnownAccountData
            }, loggerFactory);
        }

        private static void AddSocialServiceHosts(ServiceHostGroup serviceHosts, SocialHostingContext context,
            ILoggerFactory loggerFactory)
        {
            IFriendshipRepository friendshipRepository = new FriendshipRepository(
                loggerFactory.CreateLogger<FriendshipRepository>(), context.DatabaseRecoveryMonitor);
            IFriendshipUseCase friendshipUseCase = new FriendshipUseCase(new FriendshipDependencyContext
            {
                FriendshipRepository = friendshipRepository,
                UserRepository = context.UserRepository,
                LastKnownAccountData = context.LastKnownAccountData
            }, loggerFactory.CreateLogger<FriendshipUseCase>());
            IFriendshipRequestAuthorizer requestAuthorizer = new FriendshipRequestAuthorizer(
                context.AccountAccessPolicy, loggerFactory.CreateLogger<FriendshipRequestAuthorizer>());
            serviceHosts.Add(CreateInjectedServiceHost(() => new FriendshipService(friendshipUseCase,
                context.NotificationDispatcher, requestAuthorizer)));
            serviceHosts.Add(CreateInjectedServiceHost(() => new FriendsRequestService(friendshipUseCase,
                context.NotificationDispatcher, requestAuthorizer)));
        }

        private static ILobbyChatMessageUseCase CreateLobbyChatMessageUseCase(
            IChatInfractionRepository chatInfractionRepository, ILoggerFactory loggerFactory)
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var catalogBackup = new ChatModerationCatalogBackup(
                Path.Combine(baseDirectory, ModerationCatalogsDirectoryName),
                Path.Combine(baseDirectory, ModerationCatalogBackupsDirectoryName, ValidatedCatalogFileName));
            var moderationStartup = new ChatModerationStartup(catalogBackup,
                loggerFactory.CreateLogger<ChatModerationStartup>());
            ChatModerationPreparation moderationPreparation = moderationStartup.PrepareChatModeration();
            return new LobbyChatMessageUseCase(moderationPreparation, chatInfractionRepository,
                loggerFactory.CreateLogger<LobbyChatMessageUseCase>());
        }

        private static ServiceHost CreateInjectedServiceHost<TService>(Func<TService> serviceFactory)
            where TService : class
        {
            var serviceHost = new ServiceHost(typeof(TService));
            serviceHost.Description.Behaviors.Add(new DependencyInjectionServiceBehavior(
                new FuncInstanceProvider<TService>(serviceFactory)));
            return serviceHost;
        }

        private static ServiceHost CreateUserLoginServiceHost(IUserLoginUseCase userLoginUseCase,
            IGuestParticipantCredentialRegistry guestCredentialRegistry, ILoggerFactory loggerFactory)
        {
            var loginServiceDependencies = new UserLoginServiceDependencyContext
            {
                UserLoginUseCase = userLoginUseCase,
                GuestCredentialRegistry = guestCredentialRegistry
            };
            ILoggerService userLoginServiceLogger = loggerFactory.CreateLogger<UserLoginService>();
            return CreateInjectedServiceHost(() => new UserLoginService(loginServiceDependencies,
                userLoginServiceLogger));
        }

        private static ServiceHost CreateLobbyServiceHost(LobbyHostingContext context)
        {
            ILoggerFactory loggerFactory = context.LoggerFactory;
            var identifierGenerator = new GuidIdentifierGenerator();
            var matchUseCase = new MatchUseCase(new InMemoryMatchStateStore(), new SecureMissionDeckDealer(),
                new MatchExecutionDependencyContext
                {
                    Logger = loggerFactory.CreateLogger<MatchUseCase>(),
                    MatchClock = context.MatchClock,
                    IdentifierGenerator = identifierGenerator,
                    ParticipantPresence = new LobbyMatchPresence(context.ConnectionRegistry,
                        loggerFactory.CreateLogger<LobbyMatchPresence>()),
                    ExperienceRepository = context.ExperienceRepository
                });
            var lobbyUseCase = new LobbyUseCase(
                new LobbyUseCaseDependencyContext
                {
                    AccountSessions = context.AccountSessions,
                    AccountOperations = context.AccountOperations,
                    LobbyHostSelection = new LobbyHostSelection(),
                    MatchUseCase = matchUseCase,
                    LobbyCodeGenerator = new RandomLobbyCodeGenerator(),
                    IdentifierGenerator = identifierGenerator
                },
                loggerFactory.CreateLogger<LobbyUseCase>());
            context.Participation = lobbyUseCase;
            ILoggerService lobbyServiceLogger = loggerFactory.CreateLogger<LobbyService>();
            var lobbyServiceDependencies = new LobbyServiceDependencyContext
            {
                LobbyUseCase = lobbyUseCase,
                ChatMessageUseCase = context.ChatMessageUseCase,
                AccountAccessPolicy = context.AccountAccessPolicy,
                GuestCredentialRegistry = context.GuestCredentialRegistry,
                ConnectionRegistry = context.ConnectionRegistry,
                MatchClock = context.MatchClock
            };
            Func<LobbyService> createLobbyService = () => new LobbyService(lobbyServiceDependencies,
                lobbyServiceLogger);
            ServiceHost serviceHost = CreateInjectedServiceHost(createLobbyService);
            LobbyService schedulerLobbyService = createLobbyService();
            var scheduler = new MissionTransitionScheduler(matchUseCase, schedulerLobbyService,
                loggerFactory.CreateLogger<MissionTransitionScheduler>());
            var presenceMonitor = new MatchPresenceMonitorScheduler(matchUseCase, schedulerLobbyService,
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
            AccountDeletionDependencyContext deletionDependencies,
            AccountManagementDependencyContext managementDependencies, ILoggerFactory loggerFactory)
        {
            var accountManagementUseCase = new AccountManagementUseCase(managementDependencies,
                loggerFactory.CreateLogger<AccountManagementUseCase>());
            ILoggerService accountManagementServiceLogger = loggerFactory.CreateLogger<AccountManagementService>();
            return CreateInjectedServiceHost(() => new AccountManagementService(accountManagementUseCase,
                accountManagementServiceLogger,
                new AccountDeletionUseCase(deletionDependencies, accountManagementServiceLogger)));
        }
    }
}
