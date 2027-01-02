using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Domain;
using NSubstitute;
using NUnit.Framework;
using Services.DataContracts;
using Services.Services;
using TestSupport;

namespace Server.Services.Tests.PlayerProfiles
{
    [TestFixture]
    public sealed class TestsPlayerProfileService
    {
        private const int ProfileOwnerUserId = 401;
        private const string LobbyCode = "GST33";
        private const string GuestToken = "guest-token";
        private const string AccountToken = "account-token";
        private const byte UnknownCardSkinId = 99;
        private const int PlayersBeyondRoomCapacity = LobbyRoomRules.MaximumPlayerLimit + 1;

        private IPlayerProfileUseCase _profileUseCase;
        private ICardSkinUseCase _cardSkinUseCase;
        private IGuestLobbyProfileAccess _guestAccess;
        private PlayerProfileService _service;

        [SetUp]
        public void SetUp()
        {
            _profileUseCase = Substitute.For<IPlayerProfileUseCase>();
            _cardSkinUseCase = Substitute.For<ICardSkinUseCase>();
            _guestAccess = Substitute.For<IGuestLobbyProfileAccess>();
            IAccountAccessPolicy accountAccess = Substitute.For<IAccountAccessPolicy>();
            accountAccess.ResolveAllowedAccountUserId(AccountToken).Returns(ProfileOwnerUserId);
            _service = new PlayerProfileService(new PlayerProfileServiceDependencyContext
            {
                PlayerProfileUseCase = _profileUseCase,
                CardSkinUseCase = _cardSkinUseCase,
                AccountAccessPolicy = accountAccess,
                GuestLobbyProfileAccess = _guestAccess
            });
        }

        [Test]
        public void GetPublicProfile_GuestTokenWithoutViewerIdentifier_ReturnsProfile()
        {
            _profileUseCase.GetPublicProfile(ProfileOwnerUserId, Arg.Any<string>())
                .Returns(new PublicPlayerProfile { ProfileOwnerUserId = ProfileOwnerUserId });
            _guestAccess.CanViewProfile(Arg.Any<GuestLobbyProfileAccessRequest>()).Returns(true);

            PublicPlayerProfileDetails profile = _service.GetPublicProfile(new PublicPlayerProfileLookup
            {
                ProfileOwnerUserId = ProfileOwnerUserId,
                GuestSessionToken = GuestToken,
                LobbyCode = LobbyCode
            });

            Assert.That(profile.ProfileOwnerUserId, Is.EqualTo(ProfileOwnerUserId));
        }

        [Test]
        public void GetOwnProfile_EquippedSkin_ReturnsSkinIdentifier()
        {
            _profileUseCase.GetOwnProfile(ProfileOwnerUserId)
                .Returns(new OwnPlayerProfile { EquippedCardSkin = CardSkin.Gold });

            PlayerProfileDetails profile = _service.GetOwnProfile(AccountToken);

            Assert.That(profile.EquippedCardSkinId, Is.EqualTo((byte)CardSkin.Gold));
        }

        [Test]
        public void GetOwnProfile_ExistingAccount_ReturnsRequiredLevels()
        {
            _profileUseCase.GetOwnProfile(ProfileOwnerUserId).Returns(new OwnPlayerProfile());

            PlayerProfileDetails profile = _service.GetOwnProfile(AccountToken);

            Assert.That(profile.CardSkins.ToDictionary(skin => (CardSkin)skin.CardSkinId, skin => skin.RequiredLevel),
                Is.EqualTo(CardSkinUnlockPolicy.RequiredLevels));
        }

        [Test]
        public void ChangeOwnCardSkin_UnlockedSkin_ReturnsEquippedIdentifier()
        {
            _cardSkinUseCase.ChangeOwnCardSkin(ProfileOwnerUserId, CardSkin.Silver)
                .Returns(CardSkinChangeStatus.Changed);

            byte equippedCardSkinId = _service.ChangeOwnCardSkin(CreateChange(AccountToken));

            Assert.That(equippedCardSkinId, Is.EqualTo((byte)CardSkin.Silver));
        }

        [TestCase(CardSkinChangeStatus.UnknownCardSkin, PlayerProfileFailureReason.InvalidCardSkin)]
        [TestCase(CardSkinChangeStatus.LevelRequired, PlayerProfileFailureReason.CardSkinLocked)]
        [TestCase(CardSkinChangeStatus.MatchInProgress, PlayerProfileFailureReason.MatchInProgress)]
        [TestCase(CardSkinChangeStatus.AccountNotFound, PlayerProfileFailureReason.ProfileNotFound)]
        public void ChangeOwnCardSkin_RejectedChange_ThrowsDeclaredFault(CardSkinChangeStatus status,
            PlayerProfileFailureReason expectedReason)
        {
            _cardSkinUseCase.ChangeOwnCardSkin(ProfileOwnerUserId, CardSkin.Silver).Returns(status);

            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.ChangeOwnCardSkin(CreateChange(AccountToken)));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(expectedReason));
        }

        [Test]
        public void ChangeOwnCardSkin_UnknownIdentifier_ThrowsInvalidCardSkin()
        {
            CardSkinChange change = CreateChange(AccountToken);
            change.CardSkinId = UnknownCardSkinId;

            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.ChangeOwnCardSkin(change));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.InvalidCardSkin));
        }

        [Test]
        public void ChangeOwnCardSkin_UnknownSession_ThrowsAccessDenied()
        {
            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.ChangeOwnCardSkin(CreateChange(GuestToken)));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.AccessDenied));
        }

        [Test]
        public void GetEquippedCardSkins_MoreThanRoomCapacity_ThrowsDeclaredFault()
        {
            int[] participantUserIds = Enumerable.Range(1, PlayersBeyondRoomCapacity).ToArray();

            FaultException<PlayerProfileFault> fault = ExceptionCapture.Capture<FaultException<PlayerProfileFault>>(
                () => _service.GetEquippedCardSkins(participantUserIds));

            Assert.That(fault.Detail.FailureReason, Is.EqualTo(PlayerProfileFailureReason.ProfileNotFound));
        }

        private static CardSkinChange CreateChange(string accountSessionToken)
        {
            return new CardSkinChange
            {
                AccountSessionToken = accountSessionToken,
                CardSkinId = (byte)CardSkin.Silver
            };
        }
    }
}
