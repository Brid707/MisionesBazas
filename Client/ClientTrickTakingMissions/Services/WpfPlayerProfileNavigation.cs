using System;
using Model.Services;
using View.Views;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>Opens a profile window without replacing or unloading the current lobby page.</summary>
    internal sealed class WpfPlayerProfileNavigation : IPlayerProfileNavigation
    {
        private readonly Func<int, PlayerProfileWindow> _createWindowByUserId;
        private readonly Func<PublicPlayerProfileDetails, PlayerProfileWindow> _createLoadedWindow;

        public WpfPlayerProfileNavigation(Func<int, PlayerProfileWindow> createWindowByUserId,
            Func<PublicPlayerProfileDetails, PlayerProfileWindow> createLoadedWindow)
        {
            _createWindowByUserId = createWindowByUserId;
            _createLoadedWindow = createLoadedWindow;
        }

        public void OpenProfileByUserId(int profileOwnerUserId)
        {
            ModalDialogPresenter.ShowWithActiveOwner(_createWindowByUserId(profileOwnerUserId));
        }

        public void OpenLoadedProfile(PublicPlayerProfileDetails profile)
        {
            ModalDialogPresenter.ShowWithActiveOwner(_createLoadedWindow(profile));
        }
    }
}
