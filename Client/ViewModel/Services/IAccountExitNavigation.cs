namespace ViewModel.Services
{
    /// <summary>Ends an account UI session without retaining navigation entries containing its private data.</summary>
    public interface IAccountExitNavigation
    {
        void ReturnHomeAndClearHistory();

        void ReturnToSignInAndClearHistory();
    }
}
