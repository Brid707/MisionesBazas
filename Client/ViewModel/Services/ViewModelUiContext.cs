using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Models;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups core UI navigation, dialog, session and logging collaborators without exceeding three parameters.
    /// </summary>
    public sealed class ViewModelUiContext
    {
        public ViewModelUiContext(INavigationService navigationService, IDialogService dialogService,
            ILoggerService logger)
        {
            NavigationService = navigationService;
            DialogService = dialogService;
            Logger = logger;
        }

        public PlayerProfileCommandGroup PlayerProfiles { get; set; } =
            new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext());

        public IUserSession UserSession { get; set; }

        public INetworkConnectivityMonitor NetworkMonitor { get; set; }

        public INavigationService NavigationService { get; }

        public IDialogService DialogService { get; }

        public ILoggerService Logger { get; }
    }
}
