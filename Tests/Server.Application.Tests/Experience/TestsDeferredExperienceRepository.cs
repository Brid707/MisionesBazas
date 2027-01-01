using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using NSubstitute;
using NUnit.Framework;
using TestSupport;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Application.Tests.Experience
{
    [TestFixture]
    public sealed class TestsDeferredExperienceRepository
    {
        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ThirdUserId = 103;
        private const int LaterUserId = 104;
        private const int NobodyUserId = 0;
        private const int MissionNumber = 3;
        private const int MissionXp = 100;
        private const int SingleOccurrence = 1;
        private const int MaximumPendingGrants = 10240;
        private const int ShortRetryMilliseconds = 10;
        private const int QuietPeriodMilliseconds = 150;
        private const int WaitTimeoutMilliseconds = 5000;
        private static readonly int[] MissionUserIds = { FirstUserId, SecondUserId, ThirdUserId };
        private static readonly TimeSpan ShortRetryInterval = TimeSpan.FromMilliseconds(ShortRetryMilliseconds);
        private static readonly TimeSpan UnreachedRetryInterval = TimeSpan.FromHours(1);

        private ConcurrentQueue<MissionExperienceGrantRequest> _attempts;
        private ConcurrentQueue<MissionExperienceGrantRequest> _savedGrants;
        private IDatabaseRecoveryMonitor _recoveryMonitor;
        private ILoggerService _logger;
        private ManualResetEventSlim _storageGate;
        private DeferredExperienceRepository _repository;
        private Action _onFailedAttempt;
        private volatile bool _isStorageAvailable;
        private int _rejectedUserId;
        private int _failingUserId;
        private int _activeCallCount;
        private int _maximumActiveCallCount;
        private int _processedGrantCount;

        [SetUp]
        public void SetUp()
        {
            _attempts = new ConcurrentQueue<MissionExperienceGrantRequest>();
            _savedGrants = new ConcurrentQueue<MissionExperienceGrantRequest>();
            _recoveryMonitor = Substitute.For<IDatabaseRecoveryMonitor>();
            _logger = Substitute.For<ILoggerService>();
            _logger.When(logger => logger.Information(Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(_ => Interlocked.Increment(ref _processedGrantCount));
            _storageGate = new ManualResetEventSlim(true);
            _onFailedAttempt = null;
            _isStorageAvailable = false;
            _rejectedUserId = NobodyUserId;
            _failingUserId = NobodyUserId;
            _activeCallCount = 0;
            _maximumActiveCallCount = 0;
            _processedGrantCount = 0;
            CreateRepository(UnreachedRetryInterval);
        }

        [TearDown]
        public void TearDown()
        {
            _storageGate.Set();
            _repository.Dispose();
            SpinWait.SpinUntil(() => Volatile.Read(ref _activeCallCount) == 0, WaitTimeoutMilliseconds);
            _storageGate.Dispose();
        }

        [Test]
        public void GrantMissionExperience_StorageAvailable_SavesRequestUnchanged()
        {
            _isStorageAvailable = true;
            MissionExperienceGrantRequest request = CreateGrant(MissionUserIds);

            _repository.GrantMissionExperience(request);

            Assert.That(_savedGrants, Is.EqualTo(new[] { request }));
        }

        [Test]
        public void GrantMissionExperience_StorageUnavailable_InformsCaller()
        {
            TestDelegate grantExperience = () => _repository.GrantMissionExperience(CreateGrant(MissionUserIds));

            Assert.That(grantExperience, Throws.InvalidOperationException);
        }

        [Test]
        public void DatabaseRecovered_PendingGrant_SavesEveryPlayer()
        {
            DeferGrant(MissionUserIds);
            _isStorageAvailable = true;

            AnnounceRecovery();
            WaitForProcessedGrants(MissionUserIds.Length);

            Assert.That(ReadSavedUserIds(), Is.EqualTo(MissionUserIds));
        }

        [Test]
        public void DatabaseRecovered_PendingGrant_SavesPlayersSeparately()
        {
            DeferGrant(MissionUserIds);
            _isStorageAvailable = true;

            AnnounceRecovery();
            WaitForProcessedGrants(MissionUserIds.Length);

            Assert.That(_savedGrants.Select(grant => grant.EligibleUserIds.Count),
                Is.All.EqualTo(SingleOccurrence));
        }

        [Test]
        public void DatabaseRecovered_PendingGrant_KeepsMatchMissionAndExperience()
        {
            MissionExperienceGrantRequest request = CreateGrant(new[] { FirstUserId });
            ExceptionCapture.Capture<InvalidOperationException>(() => _repository.GrantMissionExperience(request));
            _isStorageAvailable = true;

            AnnounceRecovery();
            WaitForProcessedGrants(SingleOccurrence);

            Assert.That(_savedGrants.Select(ReadRewardValues), Is.EqualTo(new[] { ReadRewardValues(request) }));
        }

        [Test]
        public void GrantMissionExperience_RecoveryNeverAnnounced_SavesOnRetry()
        {
            RecreateRepository(ShortRetryInterval);
            DeferGrant(MissionUserIds);

            _isStorageAvailable = true;
            WaitForProcessedGrants(MissionUserIds.Length);

            Assert.That(ReadSavedUserIds(), Is.EquivalentTo(MissionUserIds));
        }

        [Test]
        public void GrantMissionExperience_RecoveryAnnouncedDuringFailedAttempt_SavesOnRetry()
        {
            RecreateRepository(ShortRetryInterval);
            _onFailedAttempt = RecoverStorage;

            DeferGrant(MissionUserIds);
            WaitForProcessedGrants(MissionUserIds.Length);

            Assert.That(ReadSavedUserIds(), Is.EquivalentTo(MissionUserIds));
        }

        [Test]
        public void DatabaseRecovered_AnnouncedRepeatedly_SavesEachPlayerOnce()
        {
            DeferGrant(MissionUserIds);
            _isStorageAvailable = true;

            AnnounceRecovery();
            AnnounceRecovery();
            WaitForProcessedGrants(MissionUserIds.Length);
            AnnounceRecovery();
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(ReadSavedUserIds(), Is.EqualTo(MissionUserIds));
        }

        [Test]
        public void DatabaseRecovered_AnnouncedDuringReplay_DoesNotOverlapReplays()
        {
            DeferGrant(MissionUserIds);
            _isStorageAvailable = true;
            _storageGate.Reset();
            AnnounceRecovery();
            SpinWait.SpinUntil(() => Volatile.Read(ref _activeCallCount) > 0, WaitTimeoutMilliseconds);

            AnnounceRecovery();
            Thread.Sleep(QuietPeriodMilliseconds);
            _storageGate.Set();
            WaitForProcessedGrants(MissionUserIds.Length);

            Assert.That(_maximumActiveCallCount, Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void DatabaseRecovered_ReplayFails_KeepsGrantsUntilSaved()
        {
            RecreateRepository(ShortRetryInterval);
            DeferGrant(MissionUserIds);
            int initialAttemptCount = _attempts.Count;
            SpinWait.SpinUntil(() => _attempts.Count > initialAttemptCount, WaitTimeoutMilliseconds);

            _isStorageAvailable = true;
            WaitForProcessedGrants(MissionUserIds.Length);

            Assert.That(ReadSavedUserIds(), Is.EquivalentTo(MissionUserIds));
        }

        [Test]
        public void DatabaseRecovered_OnePlayerKeepsFailing_SavesOtherPlayers()
        {
            RecreateRepository(ShortRetryInterval);
            DeferGrant(MissionUserIds);
            _failingUserId = FirstUserId;

            _isStorageAvailable = true;
            WaitForProcessedGrants(MissionUserIds.Length - SingleOccurrence);

            Assert.That(ReadSavedUserIds(), Is.EquivalentTo(new[] { SecondUserId, ThirdUserId }));
        }

        [Test]
        public void DatabaseRecovered_RejectedPlayer_SavesOtherPlayers()
        {
            DeferGrant(MissionUserIds);
            _rejectedUserId = FirstUserId;
            _isStorageAvailable = true;

            AnnounceRecovery();
            WaitForProcessedGrants(MissionUserIds.Length - SingleOccurrence);

            Assert.That(ReadSavedUserIds(), Is.EqualTo(new[] { SecondUserId, ThirdUserId }));
        }

        [Test]
        public void DatabaseRecovered_RejectedPlayer_DoesNotRetry()
        {
            RecreateRepository(ShortRetryInterval);
            _rejectedUserId = FirstUserId;
            _isStorageAvailable = true;

            DeferGrant(MissionUserIds);
            WaitForProcessedGrants(MissionUserIds.Length - SingleOccurrence);
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_attempts.Count(grant => grant.EligibleUserIds.SequenceEqual(new[] { FirstUserId })),
                Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void GrantMissionExperience_PreviousGrantPending_DoesNotCallStorage()
        {
            DeferGrant(MissionUserIds);
            int previousAttemptCount = _attempts.Count;

            DeferGrant(new[] { LaterUserId });

            Assert.That(_attempts, Has.Count.EqualTo(previousAttemptCount));
        }

        [Test]
        public void GrantMissionExperience_PreviousGrantPending_InformsCaller()
        {
            DeferGrant(MissionUserIds);
            MissionExperienceGrantRequest laterRequest = CreateGrant(new[] { LaterUserId });

            TestDelegate grantExperience = () => _repository.GrantMissionExperience(laterRequest);

            Assert.That(grantExperience, Throws.InvalidOperationException);
        }

        [Test]
        public void GrantMissionExperience_PendingGrantsProcessed_CallsStorageAgain()
        {
            DeferGrant(MissionUserIds);
            _isStorageAvailable = true;
            AnnounceRecovery();
            WaitForProcessedGrants(MissionUserIds.Length);
            MissionExperienceGrantRequest laterRequest = CreateGrant(new[] { LaterUserId });

            _repository.GrantMissionExperience(laterRequest);

            Assert.That(_savedGrants.Last(), Is.SameAs(laterRequest));
        }

        [Test]
        public void GrantMissionExperience_PendingCapacityExceeded_LogsLostGrant()
        {
            int[] userIds = Enumerable.Range(FirstUserId, MaximumPendingGrants + SingleOccurrence).ToArray();

            DeferGrant(userIds);

            Assert.That(CountLoggedCalls(nameof(ILoggerService.Error)), Is.EqualTo(SingleOccurrence));
        }

        [Test]
        public void Dispose_PendingGrant_StopsReplaying()
        {
            DeferGrant(MissionUserIds);
            _isStorageAvailable = true;

            _repository.Dispose();
            AnnounceRecovery();
            Thread.Sleep(QuietPeriodMilliseconds);

            Assert.That(_savedGrants, Is.Empty);
        }

        [Test]
        public void Dispose_PendingGrant_LogsLostGrants()
        {
            DeferGrant(MissionUserIds);
            _logger.ClearReceivedCalls();

            _repository.Dispose();

            Assert.That(CountLoggedCalls(nameof(ILoggerService.Warning)), Is.EqualTo(SingleOccurrence));
        }

        private void RecreateRepository(TimeSpan retryInterval)
        {
            _repository.Dispose();
            CreateRepository(retryInterval);
        }

        private void CreateRepository(TimeSpan retryInterval)
        {
            IExperienceRepository storage = Substitute.For<IExperienceRepository>();
            storage.When(repository => repository.GrantMissionExperience(Arg.Any<MissionExperienceGrantRequest>()))
                .Do(callInfo => ReceiveGrant(callInfo.Arg<MissionExperienceGrantRequest>()));
            _repository = new DeferredExperienceRepository(new DeferredExperienceDependencyContext
            {
                ExperienceRepository = storage,
                DatabaseRecoveryMonitor = _recoveryMonitor,
                RetryInterval = retryInterval
            }, _logger);
        }

        private void ReceiveGrant(MissionExperienceGrantRequest request)
        {
            int activeCallCount = Interlocked.Increment(ref _activeCallCount);
            try
            {
                _maximumActiveCallCount = Math.Max(_maximumActiveCallCount, activeCallCount);
                _attempts.Enqueue(request);
                _storageGate.Wait(WaitTimeoutMilliseconds);
                SaveGrant(request);
            }
            finally
            {
                Interlocked.Decrement(ref _activeCallCount);
            }
        }

        private void SaveGrant(MissionExperienceGrantRequest request)
        {
            if (!_isStorageAvailable || request.EligibleUserIds.Contains(_failingUserId))
            {
                _onFailedAttempt?.Invoke();
                throw new InvalidOperationException();
            }

            if (request.EligibleUserIds.Contains(_rejectedUserId))
            {
                throw new MissionExperienceRejectedException();
            }

            _savedGrants.Enqueue(request);
        }

        private void DeferGrant(int[] userIds)
        {
            ExceptionCapture.Capture<InvalidOperationException>(
                () => _repository.GrantMissionExperience(CreateGrant(userIds)));
        }

        private void RecoverStorage()
        {
            _isStorageAvailable = true;
            AnnounceRecovery();
        }

        private void AnnounceRecovery()
        {
            _recoveryMonitor.DatabaseRecovered += Raise.Event();
        }

        private void WaitForProcessedGrants(int grantCount)
        {
            SpinWait.SpinUntil(() => Volatile.Read(ref _processedGrantCount) >= grantCount, WaitTimeoutMilliseconds);
        }

        private int[] ReadSavedUserIds()
        {
            return _savedGrants.SelectMany(grant => grant.EligibleUserIds).ToArray();
        }

        private int CountLoggedCalls(string methodName)
        {
            return _logger.ReceivedCalls().Count(call => call.GetMethodInfo().Name == methodName);
        }

        private static object[] ReadRewardValues(MissionExperienceGrantRequest grant)
        {
            return new object[] { grant.MatchId, grant.MissionNumber, grant.XpPerPlayer };
        }

        private static MissionExperienceGrantRequest CreateGrant(int[] userIds)
        {
            return new MissionExperienceGrantRequest
            {
                MatchId = Guid.NewGuid(),
                MissionNumber = MissionNumber,
                XpPerPlayer = MissionXp,
                EligibleUserIds = userIds
            };
        }
    }
}
