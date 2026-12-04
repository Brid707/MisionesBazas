using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using Application.Models;
using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Server.Host.Tests.Gameplay
{
    [TestFixture]
    public sealed class TestsHostSchedulers
    {
        private const string HostAssemblyName = "Host";
        private const string TransitionSchedulerTypeName = "Host.Gameplay.MissionTransitionScheduler";
        private const string PresenceMonitorSchedulerTypeName = "Host.Gameplay.MatchPresenceMonitorScheduler";
        private const string ScanDueTransitionsMethodName = "ScanDueTransitions";
        private const string ExecuteWorkerMethodName = "ExecuteWorker";
        private const string OnWorkerCompletedMethodName = "OnWorkerCompleted";
        private const string OnScanCompletedMethodName = "OnScanCompleted";
        private const string OnHostStoppedMethodName = "OnHostStopped";
        private const string EvaluateActiveMatchesMethodName = "EvaluateActiveMatches";

        private const string LobbyCode = "SCH10";
        private const string FaultMessage = "Simulated scheduler failure";

        private const int FirstUserId = 101;
        private const int SecondUserId = 102;
        private const int ZeroCount = 0;
        private const int SingleCallCount = 1;
        private const int TwoCallsCount = 2;
        private const long CommittedVersion = 12L;

        [Test]
        public void ScanDueTransitions_NoActiveWorkers_RequestsMaximumConcurrentPreparations()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            int capturedCapacity = ZeroCount;
            matchUseCase.TakeDueMissionTransitions(Arg.Any<int>()).Returns(callInfo =>
            {
                capturedCapacity = callInfo.Arg<int>();
                return Array.Empty<MissionTransitionWork>();
            });
            object scheduler = CreateTransitionScheduler(matchUseCase, Substitute.For<IMatchStateChangePublisher>(),
                Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(scheduler, ScanDueTransitionsMethodName);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(capturedCapacity, Is.EqualTo(MissionTransitionPolicy.MaximumConcurrentPreparations));
        }

        [Test]
        public void ExecuteWorker_StateChanged_PublishesMatchStateChange()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            IMatchStateChangePublisher publisher = Substitute.For<IMatchStateChangePublisher>();
            MissionTransitionWork work = CreateTransitionWork();
            matchUseCase.ExecuteScheduledMissionTransition(work, Arg.Any<CancellationToken>()).Returns(
                new MissionTransitionExecutionResult
                {
                    LobbyCode = LobbyCode,
                    HasStateChanged = true,
                    CommittedMatchStateVersion = CommittedVersion
                });
            string publishedLobby = null;
            long publishedVersion = ZeroCount;
            publisher.When(port => port.PublishMatchStateChange(Arg.Any<string>(), Arg.Any<long>()))
                .Do(callInfo =>
                {
                    publishedLobby = callInfo.Arg<string>();
                    publishedVersion = callInfo.Arg<long>();
                });
            object scheduler = CreateTransitionScheduler(matchUseCase, publisher, Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(scheduler, ExecuteWorkerMethodName, work);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(publishedLobby == LobbyCode && publishedVersion == CommittedVersion, Is.True);
        }

        [Test]
        public void ExecuteWorker_StateUnchanged_DoesNotPublishMatchStateChange()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            IMatchStateChangePublisher publisher = Substitute.For<IMatchStateChangePublisher>();
            MissionTransitionWork work = CreateTransitionWork();
            matchUseCase.ExecuteScheduledMissionTransition(work, Arg.Any<CancellationToken>()).Returns(
                new MissionTransitionExecutionResult
                {
                    LobbyCode = LobbyCode,
                    HasStateChanged = false,
                    CommittedMatchStateVersion = CommittedVersion
                });
            bool hasPublished = false;
            publisher.When(port => port.PublishMatchStateChange(Arg.Any<string>(), Arg.Any<long>()))
                .Do(_ => hasPublished = true);
            object scheduler = CreateTransitionScheduler(matchUseCase, publisher, Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(scheduler, ExecuteWorkerMethodName, work);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(hasPublished, Is.False);
        }

        [Test]
        public void OnWorkerCompleted_FaultedTask_LogsErrorAndReleasesWithFailureFlag()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            ILoggerService logger = Substitute.For<ILoggerService>();
            MissionTransitionWork work = CreateTransitionWork();
            Task faultedTask = Task.FromException(new InvalidOperationException(FaultMessage));
            bool hasLoggedError = false;
            bool hasReleasedAsFailed = false;
            logger.When(log => log.Error(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedError = true);
            matchUseCase.ReleaseMissionTransitionReservation(work, true).Returns(_ =>
            {
                hasReleasedAsFailed = true;
                return new MissionTransitionExecutionResult { LobbyCode = LobbyCode };
            });
            object scheduler = CreateTransitionScheduler(matchUseCase, Substitute.For<IMatchStateChangePublisher>(),
                logger);

            try
            {
                InvokeNonPublicMethod(scheduler, OnWorkerCompletedMethodName, faultedTask, work);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(hasLoggedError && hasReleasedAsFailed, Is.True);
        }

        [Test]
        public void OnWorkerCompleted_CanceledTask_ReleasesWithoutFailureFlag()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            MissionTransitionWork work = CreateTransitionWork();
            using CancellationTokenSource tokenSource = new CancellationTokenSource();
            tokenSource.Cancel();
            Task canceledTask = Task.FromCanceled(tokenSource.Token);
            bool hasReleasedWithoutFailure = false;
            matchUseCase.ReleaseMissionTransitionReservation(work, false).Returns(_ =>
            {
                hasReleasedWithoutFailure = true;
                return new MissionTransitionExecutionResult { LobbyCode = LobbyCode };
            });
            object scheduler = CreateTransitionScheduler(matchUseCase, Substitute.For<IMatchStateChangePublisher>(),
                Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(scheduler, OnWorkerCompletedMethodName, canceledTask, work);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(hasReleasedWithoutFailure, Is.True);
        }

        [Test]
        public void OnScanCompleted_TransitionSchedulerFaultedScan_LogsError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            Task faultedTask = Task.FromException(new InvalidOperationException(FaultMessage));
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedError = true);
            object scheduler = CreateTransitionScheduler(Substitute.For<IMatchUseCase>(),
                Substitute.For<IMatchStateChangePublisher>(), logger);

            try
            {
                InvokeNonPublicMethod(scheduler, OnScanCompletedMethodName, faultedTask);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(hasLoggedError, Is.True);
        }

        [Test]
        public void OnHostStopped_TransitionSchedulerCalledMultipleTimes_IsIdempotent()
        {
            object scheduler = CreateTransitionScheduler(Substitute.For<IMatchUseCase>(),
                Substitute.For<IMatchStateChangePublisher>(), Substitute.For<ILoggerService>());

            TestDelegate stopTwice = () =>
            {
                InvokePublicMethod(scheduler, OnHostStoppedMethodName, scheduler, EventArgs.Empty);
                ((IDisposable)scheduler).Dispose();
            };

            Assert.That(stopTwice, Throws.Nothing);
        }

        [Test]
        public void EvaluateActiveMatches_StateChangedAndExpiredUsers_PublishesAndExpiresEachUser()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            IMatchPresenceNotificationPort notificationPort = Substitute.For<IMatchPresenceNotificationPort>();
            matchUseCase.EvaluateActiveMatchPresences().Returns(new[]
            {
                new MatchPresenceEvaluationResult
                {
                    LobbyCode = LobbyCode,
                    HasStateChanged = true,
                    CommittedMatchStateVersion = CommittedVersion,
                    ExpiredParticipantUserIds = new[] { FirstUserId, SecondUserId }
                }
            });
            int publishCount = ZeroCount;
            List<int> expiredUsers = new List<int>();
            notificationPort.When(port => port.PublishMatchStateChange(LobbyCode, CommittedVersion))
                .Do(_ => publishCount++);
            notificationPort.When(port => port.ExpireDisconnectedMatchParticipant(LobbyCode, Arg.Any<int>()))
                .Do(callInfo => expiredUsers.Add(callInfo.Arg<int>()));
            object monitor = CreatePresenceMonitorScheduler(matchUseCase, notificationPort,
                Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(monitor, EvaluateActiveMatchesMethodName);
            }
            finally
            {
                ((IDisposable)monitor).Dispose();
            }

            Assert.That(publishCount == SingleCallCount && expiredUsers.Count == TwoCallsCount &&
                expiredUsers.Contains(FirstUserId) && expiredUsers.Contains(SecondUserId), Is.True);
        }

        [Test]
        public void EvaluateActiveMatches_StateUnchangedAndNullExpiredArray_DoesNotPublishOrExpire()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            IMatchPresenceNotificationPort notificationPort = Substitute.For<IMatchPresenceNotificationPort>();
            matchUseCase.EvaluateActiveMatchPresences().Returns(new[]
            {
                new MatchPresenceEvaluationResult
                {
                    LobbyCode = LobbyCode,
                    HasStateChanged = false,
                    CommittedMatchStateVersion = CommittedVersion,
                    ExpiredParticipantUserIds = null
                }
            });
            bool hasNotified = false;
            notificationPort.When(port => port.PublishMatchStateChange(Arg.Any<string>(), Arg.Any<long>()))
                .Do(_ => hasNotified = true);
            notificationPort.When(port => port.ExpireDisconnectedMatchParticipant(Arg.Any<string>(), Arg.Any<int>()))
                .Do(_ => hasNotified = true);
            object monitor = CreatePresenceMonitorScheduler(matchUseCase, notificationPort,
                Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(monitor, EvaluateActiveMatchesMethodName);
            }
            finally
            {
                ((IDisposable)monitor).Dispose();
            }

            Assert.That(hasNotified, Is.False);
        }

        [Test]
        public void OnScanCompleted_PresenceMonitorFaultedScan_LogsError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            Task faultedTask = Task.FromException(new InvalidOperationException(FaultMessage));
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedError = true);
            object monitor = CreatePresenceMonitorScheduler(Substitute.For<IMatchUseCase>(),
                Substitute.For<IMatchPresenceNotificationPort>(), logger);

            try
            {
                InvokeNonPublicMethod(monitor, OnScanCompletedMethodName, faultedTask);
            }
            finally
            {
                ((IDisposable)monitor).Dispose();
            }

            Assert.That(hasLoggedError, Is.True);
        }

        [Test]
        public void OnWorkerCompleted_SucceededTask_DoesNotReleaseReservation()
        {
            IMatchUseCase matchUseCase = Substitute.For<IMatchUseCase>();
            MissionTransitionWork work = CreateTransitionWork();
            bool hasReleased = false;
            matchUseCase.ReleaseMissionTransitionReservation(Arg.Any<MissionTransitionWork>(), Arg.Any<bool>())
                .Returns(_ =>
                {
                    hasReleased = true;
                    return new MissionTransitionExecutionResult { LobbyCode = LobbyCode };
                });
            object scheduler = CreateTransitionScheduler(matchUseCase, Substitute.For<IMatchStateChangePublisher>(),
                Substitute.For<ILoggerService>());

            try
            {
                InvokeNonPublicMethod(scheduler, OnWorkerCompletedMethodName, Task.CompletedTask, work);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(hasReleased, Is.False);
        }

        [Test]
        public void OnScanCompleted_TransitionSchedulerSucceededScan_DoesNotLogError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedError = true);
            object scheduler = CreateTransitionScheduler(Substitute.For<IMatchUseCase>(),
                Substitute.For<IMatchStateChangePublisher>(), logger);

            try
            {
                InvokeNonPublicMethod(scheduler, OnScanCompletedMethodName, Task.CompletedTask);
            }
            finally
            {
                ((IDisposable)scheduler).Dispose();
            }

            Assert.That(hasLoggedError, Is.False);
        }

        [Test]
        public void OnScanCompleted_PresenceMonitorSucceededScan_DoesNotLogError()
        {
            ILoggerService logger = Substitute.For<ILoggerService>();
            bool hasLoggedError = false;
            logger.When(log => log.Error(Arg.Any<string>(), Arg.Any<object[]>())).Do(_ => hasLoggedError = true);
            object monitor = CreatePresenceMonitorScheduler(Substitute.For<IMatchUseCase>(),
                Substitute.For<IMatchPresenceNotificationPort>(), logger);

            try
            {
                InvokeNonPublicMethod(monitor, OnScanCompletedMethodName, Task.CompletedTask);
            }
            finally
            {
                ((IDisposable)monitor).Dispose();
            }

            Assert.That(hasLoggedError, Is.False);
        }

        [Test]
        public void OnHostStopped_PresenceMonitorCalledMultipleTimes_IsIdempotent()
        {
            object monitor = CreatePresenceMonitorScheduler(Substitute.For<IMatchUseCase>(),
                Substitute.For<IMatchPresenceNotificationPort>(), Substitute.For<ILoggerService>());

            TestDelegate stopTwice = () =>
            {
                InvokePublicMethod(monitor, OnHostStoppedMethodName, monitor, EventArgs.Empty);
                ((IDisposable)monitor).Dispose();
            };

            Assert.That(stopTwice, Throws.Nothing);
        }

        private static object CreateTransitionScheduler(IMatchUseCase matchUseCase,
            IMatchStateChangePublisher publisher, ILoggerService logger)
        {
            Type schedulerType = Assembly.Load(HostAssemblyName).GetType(TransitionSchedulerTypeName, true);
            return Activator.CreateInstance(schedulerType, matchUseCase, publisher, logger);
        }

        private static object CreatePresenceMonitorScheduler(IMatchUseCase matchUseCase,
            IMatchPresenceNotificationPort notificationPort, ILoggerService logger)
        {
            Type monitorType = Assembly.Load(HostAssemblyName).GetType(PresenceMonitorSchedulerTypeName, true);
            return Activator.CreateInstance(monitorType, matchUseCase, notificationPort, logger);
        }

        private static void InvokeNonPublicMethod(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(target, arguments);
        }

        private static void InvokePublicMethod(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
            method.Invoke(target, arguments);
        }

        private static MissionTransitionWork CreateTransitionWork()
        {
            return new MissionTransitionWork
            {
                LobbyCode = LobbyCode,
                MatchId = Guid.NewGuid(),
                MissionTransitionScheduleId = Guid.NewGuid(),
                TransitionAction = MissionTransitionAction.RetryCurrentMission
            };
        }
    }
}
