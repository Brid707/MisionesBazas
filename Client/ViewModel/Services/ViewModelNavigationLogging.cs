using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Models;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups UI navigation, session and logging collaborators for ViewModels without modal dialog dependency.
    /// </summary>
    public sealed class ViewModelNavigationLogging
    {
        public ViewModelNavigationLogging(INavigationService navigationService, ILoggerService logger)
        {
            NavigationService = navigationService;
            Logger = logger;
        }

        public PlayerProfileCommandGroup PlayerProfiles { get; set; } =
            new PlayerProfileCommandGroup(new PlayerProfileCommandDependencyContext());

        public IUserSession UserSession { get; set; }

        public INavigationService NavigationService { get; }

        public ILoggerService Logger { get; }
    }
}
