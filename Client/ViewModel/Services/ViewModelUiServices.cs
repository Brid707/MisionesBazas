using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Models;
using ViewModel.ViewModels;

namespace ViewModel.Services
{
    /// <summary>
    /// Groups core UI navigation, dialog, session and logging collaborators without exceeding three parameters.
    /// </summary>
    public sealed class ViewModelUiServices
    {
        public ViewModelUiServices(INavigationService navigationService, IDialogService dialogService,
            ILoggerService logger)
        {
            NavigationService = navigationService;
            DialogService = dialogService;
            Logger = logger;
        }

        public PlayerProfileCommands PlayerProfiles { get; set; } =
            new PlayerProfileCommands(new PlayerProfileCommandDependencies());

        public IUserSession UserSession { get; set; }

        public INavigationService NavigationService { get; }

        public IDialogService DialogService { get; }

        public ILoggerService Logger { get; }
    }
}
