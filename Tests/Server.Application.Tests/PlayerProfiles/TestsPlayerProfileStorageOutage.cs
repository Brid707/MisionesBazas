using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TestSupport;

namespace Server.Application.Tests
{
    [TestFixture]
    public sealed class TestsPlayerProfileStorageOutage
    {
        private const int OwnerUserId = 42;
        private const int OtherUserId = 43;
        private const int LeaderboardSize = 20;
        private const int OtherLeaderboardSize = 10;
        private const int MaximumRememberedAccounts = 256;
        private const int FirstReadUserId = 1;
        private const int SecondReadUserId = 2;
        private const string OwnerUsername = "Pilot";
        private const string NewBiography = "New biography";

        private IPlayerProfileRepository _repository;
        private IExperienceRepository _experienceRepository;
        private PlayerProfileUseCase _profileUseCase;
        private bool _isStorageAvailable;
        private bool _hasStoredAccount;

        [SetUp]
        public void SetUp()
        {
            _isStorageAvailable = true;
            _hasStoredAccount = true;
            _repository = Substitute.For<IPlayerProfileRepository>();
            _repository.GetOwnProfile(Arg.Any<int>()).Returns(_ => ReadOwnProfile());
            _experienceRepository = Substitute.For<IExperienceRepository>();
            _experienceRepository.GetPlayerLeaderboard(Arg.Any<int>()).Returns(_ => ReadLeaderboard());
            _profileUseCase = new PlayerProfileUseCase(_repository, _experienceRepository,
                new LastKnownAccountDataRegistry());
        }

        [Test]
        public void GetOwnProfile_StorageFailsAfterRead_ReturnsLastKnownProfile()
        {
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _isStorageAvailable = false;

            OwnPlayerProfile profile = _profileUseCase.GetOwnProfile(OwnerUserId);

            Assert.That(profile.Username, Is.EqualTo(OwnerUsername));
        }

        [Test]
        public void GetOwnProfile_StorageFailsForAnotherAccount_PropagatesFailure()
        {
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureOwnProfileFailure(OtherUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetOwnProfile_AccountNoLongerStored_ForgetsLastKnownProfile()
        {
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _hasStoredAccount = false;
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureOwnProfileFailure(OwnerUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetOwnProfile_MoreAccountsThanCapacity_ForgetsOldestProfile()
        {
            ReadProfilesBeyondCapacity();
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureOwnProfileFailure(FirstReadUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetOwnProfile_MoreAccountsThanCapacity_KeepsNextOldestProfile()
        {
            ReadProfilesBeyondCapacity();
            _isStorageAvailable = false;

            OwnPlayerProfile profile = _profileUseCase.GetOwnProfile(SecondReadUserId);

            Assert.That(profile, Is.Not.Null);
        }

        [Test]
        public void UpdateOwnBiography_StorageFailsAfterwards_DoesNotReturnPreviousOwnProfile()
        {
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _profileUseCase.UpdateOwnBiography(OwnerUserId, NewBiography);
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureOwnProfileFailure(OwnerUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void UpdateOwnBiography_UpdateFails_DoesNotReturnPreviousProfile()
        {
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _isStorageAvailable = false;
            _repository.When(repository => repository.UpdateBiography(OwnerUserId, NewBiography))
                .Throw<PlayerProfileUnavailableException>();
            ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _profileUseCase.UpdateOwnBiography(OwnerUserId, NewBiography));

            PlayerProfileUnavailableException failure = CaptureOwnProfileFailure(OwnerUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetOwnProfile_BiographyChangesDuringRead_DoesNotKeepPreviousProfile()
        {
            _repository.GetOwnProfile(OwnerUserId).Returns(_ => ReadProfileDuringUpdate());
            _profileUseCase.GetOwnProfile(OwnerUserId);
            _isStorageAvailable = false;

            PlayerProfileUnavailableException failure = CaptureOwnProfileFailure(OwnerUserId);

            Assert.That(failure, Is.Not.Null);
        }

        [Test]
        public void GetExperienceLeaderboard_StorageFailsAfterRead_ReturnsLastKnownEntries()
        {
            _profileUseCase.GetExperienceLeaderboard(LeaderboardSize);
            _isStorageAvailable = false;

            IReadOnlyList<PlayerLevelRankingEntry> entries =
                _profileUseCase.GetExperienceLeaderboard(LeaderboardSize);

            Assert.That(entries.Select(entry => entry.IdUser), Is.EqualTo(new[] { OwnerUserId, OtherUserId }));
        }

        [Test]
        public void GetExperienceLeaderboard_StorageFailsForUnreadSize_PropagatesFailure()
        {
            _profileUseCase.GetExperienceLeaderboard(LeaderboardSize);
            _isStorageAvailable = false;

            InvalidOperationException failure = ExceptionCapture.Capture<InvalidOperationException>(()
                => _profileUseCase.GetExperienceLeaderboard(OtherLeaderboardSize));

            Assert.That(failure, Is.Not.Null);
        }

        private PlayerProfileUnavailableException CaptureOwnProfileFailure(int userId)
        {
            return ExceptionCapture.Capture<PlayerProfileUnavailableException>(()
                => _profileUseCase.GetOwnProfile(userId));
        }

        private void ReadProfilesBeyondCapacity()
        {
            for (int userId = FirstReadUserId; userId <= MaximumRememberedAccounts + FirstReadUserId; userId++)
            {
                _profileUseCase.GetOwnProfile(userId);
            }
        }

        private OwnPlayerProfile ReadProfileDuringUpdate()
        {
            OwnPlayerProfile profile = ReadOwnProfile();
            _profileUseCase.UpdateOwnBiography(OwnerUserId, NewBiography);
            return profile;
        }

        private OwnPlayerProfile ReadOwnProfile()
        {
            ThrowWhenProfilesUnavailable();
            return _hasStoredAccount ? new OwnPlayerProfile { Username = OwnerUsername } : null;
        }

        private IReadOnlyList<PlayerLevelRankingEntry> ReadLeaderboard()
        {
            if (!_isStorageAvailable)
            {
                throw new InvalidOperationException();
            }

            return new[]
            {
                new PlayerLevelRankingEntry { IdUser = OwnerUserId },
                new PlayerLevelRankingEntry { IdUser = OtherUserId }
            };
        }

        private void ThrowWhenProfilesUnavailable()
        {
            if (!_isStorageAvailable)
            {
                throw new PlayerProfileUnavailableException();
            }
        }
    }
}
