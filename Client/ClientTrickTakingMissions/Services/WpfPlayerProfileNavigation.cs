using Model.PlayerProfileService;
using View.Composition;
using ViewModel.Services;

namespace View.Services
{
    /// <summary>Opens a profile window without replacing or unloading the current lobby page.</summary>
    internal sealed class WpfPlayerProfileNavigation : IPlayerProfileNavigation
    {
        public void OpenProfileByUserId(int profileOwnerUserId)
        {
            if (ClientCompositionRoot.Current != null)
            {
                ModalDialogPresenter.ShowWithActiveOwner(
                    ClientCompositionRoot.Current.CreatePublicProfileWindowByUserId(profileOwnerUserId));
            }
        }

        public void OpenLoadedProfile(PublicPlayerProfileDetails profile)
        {
            if (ClientCompositionRoot.Current != null)
            {
                ModalDialogPresenter.ShowWithActiveOwner(
                    ClientCompositionRoot.Current.CreateLoadedPublicProfileWindow(profile));
            }
        }
    }
}
