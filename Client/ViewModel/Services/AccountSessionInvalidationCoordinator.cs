using System;
using System.Threading;
using Model.Session;
using ViewModel.Constants;
using ViewModel.Models;

namespace ViewModel.Services
{
    /// <summary>Ends one revoked local session on the UI thread without issuing more remote operations.</summary>
    public sealed class AccountSessionInvalidationCoordinator : IDisposable
    {
        private const string NavigationUnavailableMessage = "Account exit navigation is unavailable.";
        private const string NavigationFailureTemplate = "Revoked session navigation failed ({ExceptionType}).";
        private readonly ViewModelUiContext _services;
        private readonly IFriendshipSession _friendshipSession;
        private readonly ILobbySession _lobbySession;
        private readonly SynchronizationContext _uiContext;
        private bool _isDisposed;

        public AccountSessionInvalidationCoordinator(ViewModelUiContext services, IFriendshipSession friendshipSession,
            ILobbySession lobbySession)
        {
            _services = services;
            _friendshipSession = friendshipSession;
            _lobbySession = lobbySession;
            _uiContext = SynchronizationContext.Current;
            _services.UserSession.AccountSessionInvalidated += OnAccountSessionInvalidated;
        }

        private void OnAccountSessionInvalidated(object sender, AccountSessionInvalidatedEventArgs e)
        {
            if (_uiContext != null)
            {
                _uiContext.Post(EndInvalidatedSession, e);
            }
            else
            {
                EndInvalidatedSession(e);
            }
        }

        private void EndInvalidatedSession(object state)
        {
            if (!_isDisposed && state is AccountSessionInvalidatedEventArgs invalidation &&
                _services.UserSession.HasClearedInvalidatedSession(invalidation.AccountSessionVersion))
            {
                _friendshipSession.ClearSession();
                _lobbySession.ClearLobby();
                ReturnToSignIn();
            }
        }

        private void ReturnToSignIn()
        {
            try
            {
                if (_services.NavigationService is IAccountExitNavigation navigation)
                {
                    navigation.ReturnToSignInAndClearHistory();
                    _services.DialogService.ShowWarning(MessageCode.AccountSessionExpired);
                }
                else
                {
                    throw new AccountCredentialDialogException(NavigationUnavailableMessage);
                }
            }
            catch (AccountCredentialDialogException ex)
            {
                _services.Logger.Warning(NavigationFailureTemplate, ex.GetType().Name);
                _services.DialogService.ShowError(MessageCode.AccountSessionSignInUnavailable);
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _services.UserSession.AccountSessionInvalidated -= OnAccountSessionInvalidated;
        }
    }
}
