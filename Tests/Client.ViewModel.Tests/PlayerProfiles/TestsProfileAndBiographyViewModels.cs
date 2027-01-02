using System;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using ProfileImages;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.ViewModel.Tests.PlayerProfiles
{
    [TestFixture]
    public sealed class TestsProfileAndBiographyViewModels
    {
        private const string AccountSessionToken = "valid-session-token";
        private const string SampleUsername = "pilot_alpha";
        private const string UpdatedUsername = "pilot_bravo";
        private const string SampleEmail = "alpha@example.com";
        private const string UpdatedEmail = "bravo@example.com";
        private const string InitialBiography = "Ready for mission one.";
        private const string UpdatedBiography = "Ready for mission fifty.";
        private const string GuestReadOnlyFeedbackKey = "Profile_Message_GuestReadOnly";
        private const string SaveSucceededFeedbackKey = "Profile_Message_SaveSucceeded";
        private const string DraftPreservedFeedbackKey = "Profile_Message_DraftPreserved";
        private const string SaveUnconfirmedFeedbackKey = "Profile_Error_SaveUnconfirmed";
        private const string ExpectedLoadErrorFeedbackKey = "Profile_Error_ProfileUnavailable";
        private const string UnknownImageFailureCode = "UnknownCustomFailure";

        private const int RegisteredUserId = 101;
        private const int ZeroValue = 0;
        private const byte FirstSampleByte = 1;
        private const byte SecondSampleByte = 2;

        private IPlayerProfileClient _profileClient;
        private IProfileImageCache _profileImageCache;
        private IProfileImagePicker _profileImagePicker;
        private INavigationService _navigationService;
        private IUserSession _userSession;
        private ILobbySession _lobbySession;
        private IAccountCredentialDialogService _credentialDialogs;
        private IDialogService _dialogService;

        [SetUp]
        public void SetUp()
        {
            _profileClient = Substitute.For<IPlayerProfileClient>();
            _profileImageCache = Substitute.For<IProfileImageCache>();
            _profileImagePicker = Substitute.For<IProfileImagePicker>();
            _navigationService = Substitute.For<INavigationService>();
            _credentialDialogs = Substitute.For<IAccountCredentialDialogService>();
            _dialogService = Substitute.For<IDialogService>();
            _userSession = Substitute.For<IUserSession>();
            _lobbySession = Substitute.For<ILobbySession>();
            _userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = RegisteredUserId,
                Username = SampleUsername,
                Email = SampleEmail,
                AccountSessionToken = AccountSessionToken
            });
        }

        [Test]
        public void Constructor_GuestWithoutSessionToken_SetsReadOnlyFeedbackAndDisablesReload()
        {
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(Substitute.For<IUserSession>()));

            bool isGuestReadOnly = !viewModel.IsRegisteredAccount &&
                viewModel.FeedbackResourceKey == GuestReadOnlyFeedbackKey &&
                !viewModel.ReloadProfileCommand.CanExecute(null);

            Assert.That(isGuestReadOnly, Is.True);
        }

        [Test]
        public async Task LoadOwnProfileAsync_SuccessfulRead_PopulatesProfileAndEnablesEditAsync()
        {
            ConfigureProfileRead(InitialBiography);
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));

            await viewModel.LoadOwnProfileAsync();

            Assert.That(viewModel.HasLoadedProfile && viewModel.Biography == InitialBiography &&
                viewModel.EditBiographyCommand.CanExecute(null), Is.True);
        }

        [Test]
        public async Task LoadOwnProfileAsync_FailedRead_SetsPrefixedFailureFeedbackKeyAsync()
        {
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(Task.FromResult(
                new PlayerProfileClientResult { FailureReason = PlayerProfileFailureReason.ProfileUnavailable }));
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));

            await viewModel.LoadOwnProfileAsync();

            Assert.That(!viewModel.HasLoadedProfile &&
                viewModel.FeedbackResourceKey == ExpectedLoadErrorFeedbackKey, Is.True);
        }

        [Test]
        public async Task CancelBiographyCommand_WhileEditing_RevertsDraftAndExitsEditModeAsync()
        {
            ConfigureProfileRead(InitialBiography);
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));
            await viewModel.LoadOwnProfileAsync();
            viewModel.EditBiographyCommand.Execute(null);
            viewModel.BiographyDraft = UpdatedBiography;

            viewModel.CancelBiographyCommand.Execute(null);

            Assert.That(!viewModel.IsBiographyEditing && viewModel.BiographyDraft == InitialBiography, Is.True);
        }

        [Test]
        public async Task SaveBiographyCommand_SuccessfulSave_UpdatesBiographyAndSetsSucceededFeedbackAsync()
        {
            ConfigureProfileRead(InitialBiography);
            _profileClient.UpdateOwnBiographyAsync(Arg.Any<ProfileBiographyUpdate>()).Returns(Task.FromResult(
                new PlayerProfileClientResult { SavedBiography = UpdatedBiography }));
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));
            await viewModel.LoadOwnProfileAsync();
            viewModel.EditBiographyCommand.Execute(null);
            viewModel.BiographyDraft = UpdatedBiography;

            viewModel.SaveBiographyCommand.Execute(null);

            Assert.That(viewModel.Biography == UpdatedBiography && !viewModel.IsBiographyEditing &&
                viewModel.FeedbackResourceKey == SaveSucceededFeedbackKey, Is.True);
        }

        [Test]
        public async Task SaveBiographyCommand_UnconfirmedSave_LocksEditingUntilReloadAsync()
        {
            ConfigureProfileRead(InitialBiography);
            _profileClient.UpdateOwnBiographyAsync(Arg.Any<ProfileBiographyUpdate>()).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                    IsSaveUnconfirmed = true
                }));
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));
            await viewModel.LoadOwnProfileAsync();
            viewModel.EditBiographyCommand.Execute(null);
            viewModel.BiographyDraft = UpdatedBiography;

            viewModel.SaveBiographyCommand.Execute(null);

            Assert.That(viewModel.FeedbackResourceKey == SaveUnconfirmedFeedbackKey &&
                !viewModel.SaveBiographyCommand.CanExecute(null) &&
                !viewModel.CancelBiographyCommand.CanExecute(null), Is.True);
        }

        [Test]
        public async Task LoadOwnProfileAsync_AfterUnconfirmedSaveWithMatchingServerBiography_MarksSucceededAsync()
        {
            ConfigureProfileRead(InitialBiography);
            _profileClient.UpdateOwnBiographyAsync(Arg.Any<ProfileBiographyUpdate>()).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                    IsSaveUnconfirmed = true
                }));
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));
            await viewModel.LoadOwnProfileAsync();
            viewModel.EditBiographyCommand.Execute(null);
            viewModel.BiographyDraft = UpdatedBiography;
            viewModel.SaveBiographyCommand.Execute(null);
            ConfigureProfileRead(UpdatedBiography);

            await viewModel.LoadOwnProfileAsync();

            Assert.That(!viewModel.IsBiographyEditing && viewModel.FeedbackResourceKey == SaveSucceededFeedbackKey,
                Is.True);
        }

        [Test]
        public async Task LoadOwnProfileAsync_AfterUnconfirmedSaveWithOldServerBiography_PreservesDraftAsync()
        {
            ConfigureProfileRead(InitialBiography);
            _profileClient.UpdateOwnBiographyAsync(Arg.Any<ProfileBiographyUpdate>()).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                    IsSaveUnconfirmed = true
                }));
            ProfileBiographyViewModel viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));
            await viewModel.LoadOwnProfileAsync();
            viewModel.EditBiographyCommand.Execute(null);
            viewModel.BiographyDraft = UpdatedBiography;
            viewModel.SaveBiographyCommand.Execute(null);

            await viewModel.LoadOwnProfileAsync();

            Assert.That(viewModel.IsBiographyEditing && viewModel.BiographyDraft == UpdatedBiography &&
                viewModel.FeedbackResourceKey == DraftPreservedFeedbackKey, Is.True);
        }

        [Test]
        public async Task BiographyEditor_ProfileDetailsUpdated_SynchronizesProfileViewModelFieldsAsync()
        {
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    Profile = new PlayerProfileDetails
                    {
                        Username = UpdatedUsername,
                        Email = UpdatedEmail,
                        Biography = InitialBiography
                    }
                }));
            ProfileViewModel viewModel = CreateProfileViewModel();

            await viewModel.BiographyEditor.LoadOwnProfileAsync();

            Assert.That(viewModel.Username == UpdatedUsername && viewModel.Email == UpdatedEmail, Is.True);
        }

        [Test]
        public void ChangeOwnPasswordCommand_DialogConfirmed_ClearsSessionAndNavigatesToLogin()
        {
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(true);
            bool hasClearedSession = false;
            int navigatedViewId = ZeroValue;
            _userSession.When(session => session.ClearSession()).Do(_ => hasClearedSession = true);
            _navigationService.When(nav => nav.NavigateTo(Arg.Any<int>()))
                .Do(callInfo => navigatedViewId = callInfo.Arg<int>());
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(hasClearedSession && navigatedViewId == ViewId.LoginPage, Is.True);
        }

        [Test]
        public void ChangeOwnPasswordCommand_DialogConfirmed_ClearsLobby()
        {
            bool hasClearedLobby = false;
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(true);
            _lobbySession.When(session => session.ClearLobby()).Do(_ => hasClearedLobby = true);
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(hasClearedLobby, Is.True);
        }

        [Test]
        public void ChangeProfilePhotoCommand_ValidSelectedBytes_UploadsAndSetsUploadSucceeded()
        {
            byte[] selectedBytes = new[] { FirstSampleByte, SecondSampleByte };
            _profileImagePicker.PickProfileImageAsync().Returns(Task.FromResult(new ProfileImageSelection
            {
                SelectedProfileImageBytes = selectedBytes,
                SelectionFeedback = ProfileImageFeedback.None
            }));
            bool hasUploaded = false;
            _profileImageCache.ChangeOwnProfileImageAsync(selectedBytes).Returns(Task.CompletedTask);
            _profileImageCache.When(cache => cache.ChangeOwnProfileImageAsync(selectedBytes))
                .Do(_ => hasUploaded = true);
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.ChangeProfilePhotoCommand.Execute(null);

            Assert.That(hasUploaded && viewModel.ProfileImageFeedbackCode == ProfileImageFeedback.UploadSucceeded,
                Is.True);
        }

        [Test]
        public void ChangeProfilePhotoCommand_KnownOperationException_SetsParsedFeedbackCode()
        {
            byte[] selectedBytes = new[] { FirstSampleByte };
            _profileImagePicker.PickProfileImageAsync().Returns(Task.FromResult(new ProfileImageSelection
            {
                SelectedProfileImageBytes = selectedBytes,
                SelectionFeedback = ProfileImageFeedback.None
            }));
            _profileImageCache.ChangeOwnProfileImageAsync(selectedBytes).Returns(_ =>
                Task.FromException(new ProfileImageOperationException(
                    ProfileImageFailureCodeCatalog.ImageServiceBusy)));
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.ChangeProfilePhotoCommand.Execute(null);

            Assert.That(viewModel.ProfileImageFeedbackCode, Is.EqualTo(ProfileImageFeedback.ImageServiceBusy));
        }

        [Test]
        public void ChangeProfilePhotoCommand_UnknownOperationException_FallsBackToOperationFailed()
        {
            byte[] selectedBytes = new[] { FirstSampleByte };
            _profileImagePicker.PickProfileImageAsync().Returns(Task.FromResult(new ProfileImageSelection
            {
                SelectedProfileImageBytes = selectedBytes,
                SelectionFeedback = ProfileImageFeedback.None
            }));
            _profileImageCache.ChangeOwnProfileImageAsync(selectedBytes).Returns(_ =>
                Task.FromException(new ProfileImageOperationException(UnknownImageFailureCode)));
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.ChangeProfilePhotoCommand.Execute(null);

            Assert.That(viewModel.ProfileImageFeedbackCode, Is.EqualTo(ProfileImageFeedback.OperationFailed));
        }

        [Test]
        public void ActivateAndDeactivateProfileImage_ValidSession_CreatesAndClearsProfileImage()
        {
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.ActivateProfileImage();
            bool hasActivated = viewModel.ProfileImage != null;
            viewModel.DeactivateProfileImage();

            Assert.That(hasActivated && viewModel.ProfileImage == null, Is.True);
        }

        [Test]
        public void CloseCommand_ProfileViewModel_NavigatesBack()
        {
            bool hasNavigatedBack = false;
            _navigationService.When(nav => nav.GoBack()).Do(_ => hasNavigatedBack = true);
            ProfileViewModel viewModel = CreateProfileViewModel();

            viewModel.CloseCommand.Execute(null);

            Assert.That(hasNavigatedBack, Is.True);
        }

        private void ConfigureProfileRead(string biography)
        {
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(Task.FromResult(
                new PlayerProfileClientResult
                {
                    Profile = new PlayerProfileDetails
                    {
                        Username = SampleUsername,
                        Email = SampleEmail,
                        Biography = biography
                    }
                }));
        }

        [Test]
        public void ChangeOwnPasswordCommand_DialogCannotOpen_ShowsError()
        {
            const int expectedDialogFailureCode = 1089;
            _credentialDialogs.IsSignInRequiredAfterPasswordChange()
                .Returns(callInfo => throw new AccountCredentialDialogException());
            ProfileViewModel model = CreateProfileViewModel();
            int shownErrorCode = 0;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(shownErrorCode, Is.EqualTo(expectedDialogFailureCode));
        }

        [Test]
        public void ChangeOwnPasswordCommand_DialogCannotOpen_PreservesSession()
        {
            _credentialDialogs.IsSignInRequiredAfterPasswordChange()
                .Returns(callInfo => throw new AccountCredentialDialogException());
            ProfileViewModel model = CreateProfileViewModel();
            bool hasClearedSession = false;
            _userSession.When(session => session.ClearSession()).Do(_ => hasClearedSession = true);

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(hasClearedSession, Is.False);
        }

        [Test]
        public void ChangeOwnPasswordCommand_LoginNavigationFails_ShowsExitError()
        {
            const int expectedExitFailureCode = 1090;
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(true);
            _navigationService.When(navigation => navigation.NavigateTo(ViewId.LoginPage))
                .Do(_ => throw new AccountCredentialDialogException());
            ProfileViewModel model = CreateProfileViewModel();
            int shownErrorCode = 0;
            _dialogService.When(dialog => dialog.ShowError(Arg.Any<int>()))
                .Do(callInfo => shownErrorCode = callInfo.Arg<int>());

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(shownErrorCode, Is.EqualTo(expectedExitFailureCode));
        }

        [Test]
        public void ChangeOwnPasswordCommand_DialogReentersCommand_OpensOnlyOnce()
        {
            ProfileViewModel model = CreateProfileViewModel();
            int openingCount = 0;
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(_ =>
            {
                openingCount++;
                if (openingCount == 1)
                {
                    model.ChangeOwnPasswordCommand.Execute(null);
                }
                return false;
            });

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(openingCount, Is.EqualTo(1));
        }

        [Test]
        public void ChangeOwnPasswordCommand_PresentationFailsAfterUpdate_ClosesSession()
        {
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(callInfo =>
                throw new AccountCredentialDialogException("fixture-completed-dialog-failure", null, true));
            ProfileViewModel model = CreateProfileViewModel();
            bool hasClearedSession = false;
            _userSession.When(session => session.ClearSession()).Do(_ => hasClearedSession = true);

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(hasClearedSession, Is.True);
        }

        [Test]
        public void ChangeOwnPasswordCommand_LoginNavigationFails_DoesNotRestoreSession()
        {
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(true);
            _navigationService.When(navigation => navigation.NavigateTo(ViewId.LoginPage))
                .Do(_ => throw new AccountCredentialDialogException());
            _userSession.When(session => session.ClearSession())
                .Do(_ => _userSession.CurrentUser.Returns((UserSessionData)null));
            ProfileViewModel model = CreateProfileViewModel();

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(_userSession.CurrentUser, Is.Null);
        }

        [Test]
        public void ChangeOwnPasswordCommand_DialogCanceled_PreservesSession()
        {
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(false);
            ProfileViewModel model = CreateProfileViewModel();
            bool hasClearedSession = false;
            _userSession.When(session => session.ClearSession()).Do(_ => hasClearedSession = true);

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(hasClearedSession, Is.False);
        }

        [Test]
        public void ChangeOwnPasswordCommand_GuestSession_IsDisabled()
        {
            _userSession.CurrentUser.Returns(new UserSessionData());
            ProfileViewModel model = CreateProfileViewModel();

            bool canChangePassword = model.ChangeOwnPasswordCommand.CanExecute(null);

            Assert.That(canChangePassword, Is.False);
        }

        [Test]
        public void ChangeOwnPasswordCommand_AccountExitNavigationAvailable_UsesProtectedExit()
        {
            _navigationService = Substitute.For<INavigationService, IAccountExitNavigation>();
            _credentialDialogs.IsSignInRequiredAfterPasswordChange().Returns(true);
            var accountExit = (IAccountExitNavigation)_navigationService;
            bool hasUsedProtectedExit = false;
            accountExit.When(navigation => navigation.ReturnToSignInAndClearHistory())
                .Do(_ => hasUsedProtectedExit = true);
            ProfileViewModel model = CreateProfileViewModel();

            model.ChangeOwnPasswordCommand.Execute(null);

            Assert.That(hasUsedProtectedExit, Is.True);
        }

        [Test]
        public async Task LoadOwnProfileAsync_PageDeactivated_IgnoresLateReadAsync()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(completion.Task);
            var model = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));

            Task pendingRead = model.LoadOwnProfileAsync();
            model.Deactivate();
            completion.SetResult(new PlayerProfileClientResult
            {
                Profile = new PlayerProfileDetails
                {
                    Biography = InitialBiography
                }
            });
            await pendingRead;

            Assert.That(model.HasLoadedProfile, Is.False);
        }

        [Test]
        public async Task LoadOwnProfileAsync_PreviousPageRead_DoesNotReleaseCurrentBusyStateAsync()
        {
            var oldCompletion = new TaskCompletionSource<PlayerProfileClientResult>();
            var currentCompletion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(oldCompletion.Task, currentCompletion.Task);
            var model = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));

            Task oldRead = model.LoadOwnProfileAsync();
            model.Deactivate();
            model.Activate();
            Task currentRead = model.LoadOwnProfileAsync();
            oldCompletion.SetResult(new PlayerProfileClientResult());
            await oldRead;
            bool isCurrentReadBusy = model.IsBusy;
            currentCompletion.SetResult(new PlayerProfileClientResult());
            await currentRead;

            Assert.That(isCurrentReadBusy, Is.True);
        }

        [Test]
        public async Task SaveBiographyCommand_ReturnDuringPendingSave_DoesNotPermitEarlyReloadAsync()
        {
            ConfigureProfileRead(InitialBiography);
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.UpdateOwnBiographyAsync(Arg.Any<ProfileBiographyUpdate>()).Returns(completion.Task);
            var model = new ProfileBiographyViewModel(_profileClient, new OwnProfileActivity(_userSession));
            await model.LoadOwnProfileAsync();
            model.EditBiographyCommand.Execute(null);
            model.BiographyDraft = UpdatedBiography;

            model.SaveBiographyCommand.Execute(null);
            model.Deactivate();
            model.Activate();
            bool canReloadDuringSave = model.ReloadProfileCommand.CanExecute(null);
            completion.SetResult(new PlayerProfileClientResult
            {
                SavedBiography = UpdatedBiography
            });

            Assert.That(canReloadDuringSave, Is.False);
        }

        [Test]
        public async Task LoadOwnProfileAsync_SessionChanges_IgnoresPreviousFailureAsync()
        {
            var completion = new TaskCompletionSource<PlayerProfileClientResult>();
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(completion.Task);
            var model = new ProfileBiographyViewModel(_profileClient, new OwnProfileActivity(_userSession));

            Task pendingRead = model.LoadOwnProfileAsync();
            _userSession.AccountSessionVersion.Returns(1L);
            completion.SetResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.AccessDenied
            });
            await pendingRead;

            _userSession.DidNotReceive().HasInvalidatedSession(Arg.Any<AccountSessionInvalidatedEventArgs>());
        }

        private ProfileViewModel CreateProfileViewModel()
        {
            ViewModelNavigationLogging navigationLogging = new ViewModelNavigationLogging(_navigationService,
                Substitute.For<ILoggerService>())
            {
                UserSession = _userSession
            };
            ProfileInteractionDependencyContext interactions = new ProfileInteractionDependencyContext
            {
                DialogService = _dialogService,
                PlayerProfileClient = _profileClient,
                ProfileImages = _profileImageCache,
                AccountCredentials = new AccountCredentialUiContext { Dialogs = _credentialDialogs },
                LobbySession = _lobbySession
            };
            return new ProfileViewModel(navigationLogging, _profileImagePicker, interactions);
        }

        [Test]
        public async Task LoadOwnProfileAsync_NullResult_DoesNotEscapeAsync()
        {
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(
                Task.FromResult<PlayerProfileClientResult>(null));
            var viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));

            await Assert.ThatAsync(async () => await viewModel.LoadOwnProfileAsync(), Throws.Nothing);
        }

        [Test]
        public async Task LoadOwnProfileAsync_MissingProfile_ShowsUnavailableAsync()
        {
            _profileClient.GetOwnProfileAsync(AccountSessionToken).Returns(new PlayerProfileClientResult());
            var viewModel = new ProfileBiographyViewModel(_profileClient,
                new OwnProfileActivity(_userSession));

            await viewModel.LoadOwnProfileAsync();

            Assert.That(viewModel.FeedbackResourceKey, Is.EqualTo(ExpectedLoadErrorFeedbackKey));
        }
    }
}
