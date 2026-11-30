using System;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups UI navigation and logging collaborators for ViewModels without modal dialog dependency.
    /// </summary>
    public sealed class ViewModelNavigationLogging
    {
        public ViewModelNavigationLogging(INavigationService navigationService, ILoggerService logger)
        {
            NavigationService = navigationService;
            Logger = logger;
        }

        public PlayerProfileCommands PlayerProfiles { get; set; } = new PlayerProfileCommands(null, false);

        public INavigationService NavigationService { get; }

        public ILoggerService Logger { get; }
    }
}
