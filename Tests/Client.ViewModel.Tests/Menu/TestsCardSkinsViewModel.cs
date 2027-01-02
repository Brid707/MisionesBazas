using System;
using System.Linq;
using System.Threading.Tasks;
using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using ViewModel.Constants;
using ViewModel.ViewModels;
using ServerCardSkin = Domain.CardSkin;
using ServerCardSkinIdentifierMapper = Domain.CardSkinIdentifierMapper;

namespace Client.ViewModel.Tests.Menu
{
    [TestFixture]
    public sealed class TestsCardSkinsViewModel
    {
        private const string AccountSessionToken = "skins_account_session";
        private const string EquippedSuccessKey = "CardSkins_Status_EquippedSuccess";
        private const string GuestUnavailableKey = "CardSkins_Notice_GuestUnavailable";
        private const string LoadFailedKey = "CardSkins_Error_LoadFailed";
        private const string SaveUnconfirmedKey = "CardSkins_Error_SaveUnconfirmed";
        private const int SilverLevel = 4;
        private const int BelowSilverLevel = 3;
        private const int UnlockedAtSilverLevel = 3;
        private const byte UnknownCardSkinId = 99;

        private static readonly ServerCardSkin[] ServerCardSkins =
            (ServerCardSkin[])Enum.GetValues(typeof(ServerCardSkin));

        private IPlayerProfileClient _playerProfileClient;
        private IUserSession _userSession;
        private CardSkinsViewModel _viewModel;
        private CardSkinChange _sentChange;

        [SetUp]
        public void SetUp()
        {
            _sentChange = null;
            _playerProfileClient = Substitute.For<IPlayerProfileClient>();
            _userSession = Substitute.For<IUserSession>();
            _userSession.CurrentUser.Returns(new UserSessionData { AccountSessionToken = AccountSessionToken });
            _viewModel = new CardSkinsViewModel(_playerProfileClient, _userSession);
            ConfigureProfile(SilverLevel, (byte)CardSkin.Bronze);
            ConfigureChangeResult(new PlayerProfileClientResult { SavedCardSkinId = (byte)CardSkin.Silver });
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel.Dispose();
        }

        [Test]
        public void LoadSkinsCommand_RegisteredAccount_SelectsEquippedSkin()
        {
            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(new[] { _viewModel.SelectedSkin.Skin, FindEquippedSkin() },
                Is.EqualTo(new[] { CardSkin.Bronze, CardSkin.Bronze }));
        }

        [TestCase(SilverLevel, false)]
        [TestCase(BelowSilverLevel, true)]
        public void LoadSkinsCommand_LevelAtBoundary_LocksSkinAboveLevel(int level, bool isLocked)
        {
            ConfigureProfile(level, (byte)CardSkin.Default);

            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(FindSkin(CardSkin.Silver).IsLocked, Is.EqualTo(isLocked));
        }

        [Test]
        public void LoadSkinsCommand_RegisteredAccount_CountsUnlockedSkins()
        {
            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(_viewModel.UnlockedCount, Is.EqualTo(UnlockedAtSilverLevel));
        }

        [Test]
        public void LoadSkinsCommand_UnknownEquippedSkin_UsesDefault()
        {
            ConfigureProfile(SilverLevel, UnknownCardSkinId);

            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(_viewModel.SelectedSkin.Skin, Is.EqualTo(CardSkin.Default));
        }

        [TestCaseSource(nameof(ServerCardSkins))]
        public void LoadSkinsCommand_EveryServerSkin_SelectsSkinWithSameName(ServerCardSkin serverCardSkin)
        {
            ConfigureProfile(SilverLevel, ServerCardSkinIdentifierMapper.MapToIdentifier(serverCardSkin));

            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(_viewModel.SelectedSkin.Skin.ToString(), Is.EqualTo(serverCardSkin.ToString()));
        }

        [Test]
        public void Constructor_ClientSkins_MatchServerSkins()
        {
            Assert.That(_viewModel.Skins.Select(skin => skin.Skin.ToString()),
                Is.EquivalentTo(ServerCardSkins.Select(serverCardSkin => serverCardSkin.ToString())));
        }

        [Test]
        public void LoadSkinsCommand_UnknownLevel_LocksEverySkin()
        {
            ConfigureProfile(null, (byte)CardSkin.Default);

            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(_viewModel.Skins.All(skin => skin.IsLocked), Is.True);
        }

        [Test]
        public void LoadSkinsCommand_GuestSession_ShowsGuestNotice()
        {
            _userSession.CurrentUser.Returns(new UserSessionData());

            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(_viewModel.FeedbackResourceKey, Is.EqualTo(GuestUnavailableKey));
        }

        [Test]
        public void EquipSelectedSkinCommand_GuestSession_RemainsDisabled(
            [Values] CardSkin selectedSkin)
        {
            _userSession.CurrentUser.Returns(new UserSessionData());
            _viewModel.LoadSkinsCommand.Execute(null);

            FindSkin(selectedSkin).SelectCommand.Execute(null);

            Assert.That(_viewModel.EquipSelectedSkinCommand.CanExecute(null), Is.False);
        }

        [Test]
        public void LoadSkinsCommand_ProfileUnavailable_ShowsLoadError()
        {
            _playerProfileClient.GetOwnProfileAsync(AccountSessionToken).Returns(Task.FromResult(
                new PlayerProfileClientResult { FailureReason = PlayerProfileFailureReason.ProfileUnavailable }));

            _viewModel.LoadSkinsCommand.Execute(null);

            Assert.That(_viewModel.FeedbackResourceKey, Is.EqualTo(LoadFailedKey));
        }

        [TestCase(CardSkin.Silver, true)]
        [TestCase(CardSkin.Bronze, false)]
        [TestCase(CardSkin.Gold, false)]
        public void EquipSelectedSkinCommand_SelectedSkin_AllowsOnlyUnlockedAndUnequipped(CardSkin selectedSkin,
            bool canEquip)
        {
            _viewModel.LoadSkinsCommand.Execute(null);

            FindSkin(selectedSkin).SelectCommand.Execute(null);

            Assert.That(_viewModel.EquipSelectedSkinCommand.CanExecute(null), Is.EqualTo(canEquip));
        }

        [Test]
        public void EquipSelectedSkinCommand_ConfirmedChange_MarksOnlyNewSkinAsEquipped()
        {
            EquipSilver();

            Assert.That(_viewModel.Skins.Where(skin => skin.IsEquipped).Select(skin => skin.Skin),
                Is.EqualTo(new[] { CardSkin.Silver }));
        }

        [Test]
        public void EquipSelectedSkinCommand_ConfirmedChange_ShowsSuccess()
        {
            EquipSilver();

            Assert.That(_viewModel.FeedbackResourceKey, Is.EqualTo(EquippedSuccessKey));
        }

        [Test]
        public void EquipSelectedSkinCommand_Executed_SendsAccountSessionAndSkin()
        {
            EquipSilver();

            Assert.That(new object[] { _sentChange.AccountSessionToken, _sentChange.CardSkinId },
                Is.EqualTo(new object[] { AccountSessionToken, (byte)CardSkin.Silver }));
        }

        [TestCase(PlayerProfileFailureReason.CardSkinLocked, "CardSkins_Error_LevelRequired")]
        [TestCase(PlayerProfileFailureReason.MatchInProgress, "CardSkins_Error_MatchInProgress")]
        [TestCase(PlayerProfileFailureReason.InvalidCardSkin, "CardSkins_Error_InvalidSkin")]
        [TestCase(PlayerProfileFailureReason.AccessDenied, "CardSkins_Error_AccessDenied")]
        [TestCase(PlayerProfileFailureReason.ProfileUnavailable, "CardSkins_Error_SaveFailed")]
        public void EquipSelectedSkinCommand_RejectedChange_ShowsReason(PlayerProfileFailureReason failureReason,
            string expectedKey)
        {
            ConfigureChangeResult(new PlayerProfileClientResult { FailureReason = failureReason });

            EquipSilver();

            Assert.That(_viewModel.FeedbackResourceKey, Is.EqualTo(expectedKey));
        }

        [Test]
        public void EquipSelectedSkinCommand_RejectedChange_KeepsPreviousSkin()
        {
            ConfigureChangeResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.MatchInProgress
            });

            EquipSilver();

            Assert.That(FindEquippedSkin(), Is.EqualTo(CardSkin.Bronze));
        }

        [Test]
        public void EquipSelectedSkinCommand_UncertainDelivery_ShowsUnconfirmedNotice()
        {
            ConfigureChangeResult(new PlayerProfileClientResult
            {
                FailureReason = PlayerProfileFailureReason.ProfileUnavailable,
                IsSaveUnconfirmed = true
            });

            EquipSilver();

            Assert.That(_viewModel.FeedbackResourceKey, Is.EqualTo(SaveUnconfirmedKey));
        }

        [Test]
        public void SelectCommand_AfterFeedback_ClearsFeedback()
        {
            EquipSilver();

            FindSkin(CardSkin.Gold).SelectCommand.Execute(null);

            Assert.That(_viewModel.HasFeedback, Is.False);
        }

        [Test]
        public void CloseCommand_Executed_RaisesCloseRequested()
        {
            bool isCloseRequested = false;
            _viewModel.CloseRequested += (_, __) => isCloseRequested = true;

            _viewModel.CloseCommand.Execute(null);

            Assert.That(isCloseRequested, Is.True);
        }

        private void EquipSilver()
        {
            _viewModel.LoadSkinsCommand.Execute(null);
            FindSkin(CardSkin.Silver).SelectCommand.Execute(null);
            _viewModel.EquipSelectedSkinCommand.Execute(null);
        }

        private CardSkin FindEquippedSkin()
        {
            return _viewModel.Skins.Single(skin => skin.IsEquipped).Skin;
        }

        private CardSkinItemViewModel FindSkin(CardSkin cardSkin)
        {
            return _viewModel.Skins.Single(skin => skin.Skin == cardSkin);
        }

        private void ConfigureProfile(int? level, byte equippedCardSkinId)
        {
            _playerProfileClient.GetOwnProfileAsync(AccountSessionToken).Returns(
                Task.FromResult(CardSkinProfileFactory.CreateResult(level, equippedCardSkinId)));
        }

        private void ConfigureChangeResult(PlayerProfileClientResult result)
        {
            _playerProfileClient.ChangeOwnCardSkinAsync(Arg.Do<CardSkinChange>(change => _sentChange = change))
                .Returns(Task.FromResult(result));
        }
    }
}
