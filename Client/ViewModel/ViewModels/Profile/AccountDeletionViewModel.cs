using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Rules.Rules;
using ViewModel.Base;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>Requests a single, explicit self-deletion and never retries an unconfirmed result.</summary>
    public sealed class AccountDeletionViewModel : ViewModelBase, IDisposable
    {
        private const string InitialFeedbackKey = "AccountDeletion_Message_Warning";
        private const string ResultFeedbackPrefix = "AccountDeletion_Error_";
        private const string DeletedFeedbackKey = "AccountDeletion_Status_Deleted";
        private readonly AccountDeletionUiDependencyContext _dependencies;
        private string _currentPassword = string.Empty;
        private string _feedbackResourceKey = InitialFeedbackKey;
        private bool _isBusy;
        private bool _hasUnconfirmedResult;
        private bool _isCompleted;

        public AccountDeletionViewModel(AccountDeletionUiDependencyContext dependencies)
        {
            _dependencies = dependencies;
            ConfirmCommand = new AsyncRelayCommand(ConfirmDeletionAsync, CanConfirmDeletion);
            CloseCommand = new RelayCommand(Close, () => !IsBusy);
        }

        public event EventHandler PasswordCleared;

        public event EventHandler CloseRequested;

        public ICommand ConfirmCommand { get; }

        public ICommand CloseCommand { get; }

        public bool HasUnconfirmedResult => _hasUnconfirmedResult;

        public string CurrentPassword
        {
            get => _currentPassword;
            set
            {
                SetProperty(ref _currentPassword, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        public string FeedbackResourceKey
        {
            get => _feedbackResourceKey;
            private set => SetProperty(ref _feedbackResourceKey, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                SetProperty(ref _isBusy, value);
                NotifyAllCommandsCanExecuteChanged();
            }
        }

        private bool CanConfirmDeletion()
        {
            return !IsBusy && !_hasUnconfirmedResult && !_isCompleted && _dependencies.Client != null &&
                _dependencies.UserSession.CurrentUser?.IdUser > 0 &&
                !string.IsNullOrEmpty(_dependencies.UserSession.CurrentUser.AccountSessionToken) &&
                !string.IsNullOrEmpty(CurrentPassword) &&
                CurrentPassword.Length <= AccountCredentialRules.MaximumPasswordLength;
        }

        public async Task ConfirmDeletionAsync()
        {
            if (CanConfirmDeletion())
            {
                IsBusy = true;
                string sessionToken = _dependencies.UserSession.CurrentUser.AccountSessionToken;
                string password = CurrentPassword;
                CurrentPassword = string.Empty;
                PasswordCleared?.Invoke(this, EventArgs.Empty);
                try
                {
                    AccountDeletionStatus status = await _dependencies.Client.DeleteOwnAccountAsync(
                        sessionToken, password);
                    if (_dependencies.UserSession.CurrentUser?.AccountSessionToken == sessionToken)
                    {
                        ApplyDeletionResult(status);
                    }
                }
                finally
                {
                    password = null;
                    IsBusy = false;
                }
            }
        }

        private void ApplyDeletionResult(AccountDeletionStatus status)
        {
            _hasUnconfirmedResult = status == AccountDeletionStatus.ResultUnconfirmed;
            OnPropertyChanged(nameof(HasUnconfirmedResult));
            FeedbackResourceKey = status == AccountDeletionStatus.Deleted
                ? DeletedFeedbackKey : ResultFeedbackPrefix + status;
            if (status == AccountDeletionStatus.Deleted)
            {
                if (_dependencies.FriendshipSession is IAccountAvailability availability)
                {
                    availability.RecordAccountDeleted(_dependencies.UserSession.CurrentUser.IdUser);
                }
                _isCompleted = true;
                IsBusy = false;
                LeaveAccount();
                _dependencies.DialogService?.ShowInformation(MessageCode.AccountDeleted);
            }
            else if (_hasUnconfirmedResult)
            {
                _dependencies.DialogService?.ShowWarning(MessageCode.AccountDeletionUnconfirmed);
            }
        }

        private void Close()
        {
            if (_hasUnconfirmedResult)
            {
                LeaveAccount();
            }
            else
            {
                CloseRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        private void LeaveAccount()
        {
            EndAccountSession();
            CloseRequested?.Invoke(this, EventArgs.Empty);
            ReturnHomeAndClearHistory();
        }

        private void EndAccountSession()
        {
            _isCompleted = true;
            _dependencies.UserSession.ClearSession();
            _dependencies.FriendshipSession.ClearSession();
        }

        private void ReturnHomeAndClearHistory()
        {
            if (_dependencies.Navigation is IAccountExitNavigation accountExitNavigation)
            {
                accountExitNavigation.ReturnHomeAndClearHistory();
            }
            else
            {
                _dependencies.Navigation.NavigateTo(ViewId.HomeScreen);
            }
        }

        public void Dispose()
        {
            CurrentPassword = string.Empty;
            if (_hasUnconfirmedResult && !_isCompleted)
            {
                EndAccountSession();
                ReturnHomeAndClearHistory();
            }
            if (_dependencies.Client is IDisposable disposableClient)
            {
                disposableClient.Dispose();
            }
        }
    }
}
