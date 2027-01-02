namespace ViewModel.Services
{
    /// <summary>Provides protected navigation away from the own profile without changing other page flows.</summary>
    public interface IOwnProfileNavigation
    {
        void GoBackFromProfile();
    }
}
