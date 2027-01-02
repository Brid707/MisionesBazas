using System;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Domain;
using NSubstitute;
using NUnit.Framework;
using TestSupport;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsCardSkinUseCase
    {
        private const int OwnerUserId = 42;
        private const int OtherUserId = 43;
        private const int GuestUserId = -7;
        private const int SilverLevel = 4;
        private const byte UnknownCardSkinId = 5;

        private IPlayerProfileRepository _repository;
        private IAccountParticipationGuard _participation;
        private CardSkinUseCase _cardSkinUseCase;
        private CardSkin? _savedCardSkin;
        private bool _isStorageAvailable;
        private bool _isUnderAccountLock;
        private bool _hasCheckedMatchUnderLock;

        [SetUp]
        public void SetUp()
        {
            _savedCardSkin = null;
            _isStorageAvailable = true;
            _isUnderAccountLock = false;
            _hasCheckedMatchUnderLock = false;
            _repository = Substitute.For<IPlayerProfileRepository>();
            _repository.GetOwnProfile(OwnerUserId).Returns(_ => ReadOwnProfile());
            _repository.GetEquippedCardSkins(Arg.Any<int[]>()).Returns(_ => ReadEquippedCardSkins());
            _repository.When(repository => repository.UpdateEquippedCardSkin(OwnerUserId, Arg.Any<CardSkin>()))
                .Do(call => _savedCardSkin = call.Arg<CardSkin>());
            _participation = Substitute.For<IAccountParticipationGuard>();
            _participation.HasActiveMatch(OwnerUserId).Returns(_ => CheckActiveMatch());
            _cardSkinUseCase = new CardSkinUseCase(new CardSkinDependencyContext
            {
                PlayerProfileRepository = _repository,
                AccountOperations = new RecordingAccountOperationLock(this),
                Participation = _participation,
                LastKnownAccountData = new LastKnownAccountDataRegistry()
            });
        }

        [Test]
        public void ChangeOwnCardSkin_UnlockedSkin_SavesSkin()
        {
            _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver);

            Assert.That(_savedCardSkin, Is.EqualTo(CardSkin.Silver));
        }

        [Test]
        public void ChangeOwnCardSkin_UnlockedSkin_ReturnsChanged()
        {
            CardSkinChangeStatus status = _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver);

            Assert.That(status, Is.EqualTo(CardSkinChangeStatus.Changed));
        }

        [Test]
        public void ChangeOwnCardSkin_UnlockedSkin_ChecksMatchUnderAccountLock()
        {
            _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver);

            Assert.That(_hasCheckedMatchUnderLock, Is.True);
        }

        [Test]
        public void ChangeOwnCardSkin_LevelTooLow_ReturnsLevelRequired()
        {
            CardSkinChangeStatus status = _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Gold);

            Assert.That(status, Is.EqualTo(CardSkinChangeStatus.LevelRequired));
        }

        [Test]
        public void ChangeOwnCardSkin_LevelTooLow_DoesNotSave()
        {
            _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Gold);

            Assert.That(_savedCardSkin, Is.Null);
        }

        [Test]
        public void ChangeOwnCardSkin_MatchInProgress_ReturnsMatchInProgress()
        {
            _participation.HasActiveMatch(OwnerUserId).Returns(true);

            CardSkinChangeStatus status = _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver);

            Assert.That(status, Is.EqualTo(CardSkinChangeStatus.MatchInProgress));
        }

        [Test]
        public void ChangeOwnCardSkin_MatchInProgress_DoesNotSave()
        {
            _participation.HasActiveMatch(OwnerUserId).Returns(true);

            _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver);

            Assert.That(_savedCardSkin, Is.Null);
        }

        [Test]
        public void ChangeOwnCardSkin_UnknownSkin_ReturnsUnknownCardSkin()
        {
            CardSkinChangeStatus status =
                _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, (CardSkin)UnknownCardSkinId);

            Assert.That(status, Is.EqualTo(CardSkinChangeStatus.UnknownCardSkin));
        }

        [Test]
        public void ChangeOwnCardSkin_MissingAccount_ReturnsAccountNotFound()
        {
            CardSkinChangeStatus status = _cardSkinUseCase.ChangeOwnCardSkin(OtherUserId, CardSkin.Default);

            Assert.That(status, Is.EqualTo(CardSkinChangeStatus.AccountNotFound));
        }

        [Test]
        public void ChangeOwnCardSkin_StorageUnavailable_PropagatesFailure()
        {
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = ExceptionCapture.Capture<PlayerProfileUnavailableException>(
                () => _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver));

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetEquippedCardSkins_RegisteredAndGuest_ReturnsDefaultForGuest()
        {
            EquippedCardSkinData[] equipped =
                _cardSkinUseCase.GetEquippedCardSkins(new[] { OtherUserId, GuestUserId });

            Assert.That(equipped.Select(skin => skin.CardSkin),
                Is.EqualTo(new[] { CardSkin.Bronze, CardSkin.Default }));
        }

        [Test]
        public void GetEquippedCardSkins_OnlyGuests_DoesNotReadStorage()
        {
            _cardSkinUseCase.GetEquippedCardSkins(new[] { GuestUserId });

            Assert.That(_repository.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public void GetEquippedCardSkins_StorageFailsAfterRead_ReturnsLastKnownSkin()
        {
            _cardSkinUseCase.GetEquippedCardSkins(new[] { OtherUserId });
            _isStorageAvailable = false;

            EquippedCardSkinData[] equipped = _cardSkinUseCase.GetEquippedCardSkins(new[] { OtherUserId });

            Assert.That(equipped.Single().CardSkin, Is.EqualTo(CardSkin.Bronze));
        }

        [Test]
        public void GetEquippedCardSkins_StorageFailsAfterChange_ReturnsChangedSkin()
        {
            _cardSkinUseCase.ChangeOwnCardSkin(OwnerUserId, CardSkin.Silver);
            _isStorageAvailable = false;

            EquippedCardSkinData[] equipped = _cardSkinUseCase.GetEquippedCardSkins(new[] { OwnerUserId });

            Assert.That(equipped.Single().CardSkin, Is.EqualTo(CardSkin.Silver));
        }

        [Test]
        public void GetEquippedCardSkins_StorageFailsWithoutPreviousRead_ReturnsDefault()
        {
            _isStorageAvailable = false;

            EquippedCardSkinData[] equipped = _cardSkinUseCase.GetEquippedCardSkins(new[] { OtherUserId });

            Assert.That(equipped.Single().CardSkin, Is.EqualTo(CardSkin.Default));
        }

        private bool CheckActiveMatch()
        {
            _hasCheckedMatchUnderLock = _isUnderAccountLock;
            return false;
        }

        private OwnPlayerProfile ReadOwnProfile()
        {
            ThrowWhenStorageUnavailable();
            return new OwnPlayerProfile { Level = SilverLevel };
        }

        private EquippedCardSkinData[] ReadEquippedCardSkins()
        {
            ThrowWhenStorageUnavailable();
            return new[]
            {
                new EquippedCardSkinData { ProfileOwnerUserId = OtherUserId, CardSkin = CardSkin.Bronze }
            };
        }

        private void ThrowWhenStorageUnavailable()
        {
            if (!_isStorageAvailable)
            {
                throw new PlayerProfileUnavailableException();
            }
        }

        private sealed class RecordingAccountOperationLock : IAccountOperationLock
        {
            private readonly TestsCardSkinUseCase _fixture;

            internal RecordingAccountOperationLock(TestsCardSkinUseCase fixture)
            {
                _fixture = fixture;
            }

            public T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation)
            {
                _fixture._isUnderAccountLock = true;
                T result = operation();
                _fixture._isUnderAccountLock = false;
                return result;
            }
        }
    }
}
