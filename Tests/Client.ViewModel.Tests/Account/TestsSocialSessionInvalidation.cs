using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using ViewModel.Constants;
using ViewModel.Models;
using ViewModel.Services;

namespace Client.ViewModel.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsSocialSessionInvalidation
    {
        private const int AccountUserId = 101;
        private INavigationService _navigation;
        private IDialogService _dialogs;
        private IFriendshipSession _friendship;
        private ILobbySession _lobby;
        private AccountSessionInvalidationCoordinator _coordinator;
        private SynchronizationContext _previousContext;
        private QueuedContext _context;

        [SetUp]
        public void SetUp()
        {
            _previousContext = SynchronizationContext.Current;
            _context = new QueuedContext();
            SynchronizationContext.SetSynchronizationContext(_context);
            SetNewSession();
            _navigation = Substitute.For<INavigationService, IAccountExitNavigation>();
            _dialogs = Substitute.For<IDialogService>();
            _friendship = Substitute.For<IFriendshipSession>();
            _lobby = Substitute.For<ILobbySession>();
            _coordinator = new AccountSessionInvalidationCoordinator(new ViewModelUiContext(_navigation,
                _dialogs, Substitute.For<ILoggerService>())
            {
                UserSession = UserSession.Current
            }, _friendship, _lobby);
        }

        [TearDown]
        public void TearDown()
        {
            _coordinator.Dispose();
            UserSession.Current.ClearSession();
            SynchronizationContext.SetSynchronizationContext(_previousContext);
        }

        [Test]
        public void InvalidateSession_RepeatedRejection_NavigatesOnce()
        {
            long version = UserSession.Current.AccountSessionVersion;

            Invalidate(version);
            Invalidate(version);
            _context.Drain();

            ((IAccountExitNavigation)_navigation).Received(1).ReturnToSignInAndClearHistory();
        }

        [Test]
        public void InvalidateSession_RevokedAccount_ClearsSocialChannels()
        {
            long version = UserSession.Current.AccountSessionVersion;

            Invalidate(version);
            _context.Drain();

            _friendship.Received(1).ClearSession();
        }

        [Test]
        public void InvalidateSession_RevokedAccount_ClearsUserIdentity()
        {
            long version = UserSession.Current.AccountSessionVersion;

            Invalidate(version);
            _context.Drain();

            Assert.That(UserSession.Current.CurrentUser, Is.Null);
        }

        [Test]
        public void InvalidateSession_RevokedAccount_NotifiesOnce()
        {
            long version = UserSession.Current.AccountSessionVersion;

            Invalidate(version);
            _context.Drain();

            _dialogs.Received(1).ShowWarning(MessageCode.AccountSessionExpired);
        }

        [Test]
        public void InvalidateSession_NewLoginBeforeNavigation_KeepsNewIdentity()
        {
            Invalidate(UserSession.Current.AccountSessionVersion);
            SetNewSession();

            _context.Drain();

            Assert.That(UserSession.Current.CurrentUser, Is.Not.Null);
        }

        [Test]
        public void InvalidateSession_NewLoginBeforeNavigation_DoesNotNavigate()
        {
            Invalidate(UserSession.Current.AccountSessionVersion);
            SetNewSession();

            _context.Drain();

            ((IAccountExitNavigation)_navigation).DidNotReceive().ReturnToSignInAndClearHistory();
        }

        [Test]
        public void InvalidateSession_NavigationFailure_RemainsSignedOut()
        {
            ((IAccountExitNavigation)_navigation).When(service => service.ReturnToSignInAndClearHistory())
                .Do(_ => throw new AccountCredentialDialogException("fixture-navigation"));

            Invalidate(UserSession.Current.AccountSessionVersion);
            _context.Drain();

            Assert.That(UserSession.Current.CurrentUser, Is.Null);
        }

        [Test]
        public void InvalidateSession_NavigationFailure_ShowsSessionRecoveryNotice()
        {
            ((IAccountExitNavigation)_navigation).When(service => service.ReturnToSignInAndClearHistory())
                .Do(_ => throw new AccountCredentialDialogException("fixture-navigation"));

            Invalidate(UserSession.Current.AccountSessionVersion);
            _context.Drain();

            _dialogs.Received(1).ShowError(MessageCode.AccountSessionSignInUnavailable);
        }

        [Test]
        public void InvalidateSession_CoordinatorDisposed_DoesNotNavigate()
        {
            _coordinator.Dispose();

            Invalidate(UserSession.Current.AccountSessionVersion);
            _context.Drain();

            Assert.That(_navigation.ReceivedCalls(), Is.Empty);
        }

        [Test]
        public async Task RefreshActiveViewAsync_RevokedSession_DoesNotQueryAsync()
        {
            int refreshes = 0;
            using (var subscription = new AccountAvailabilitySubscription(_friendship,
                new AccountAvailabilityHandlerContext
                {
                    UserSession = UserSession.Current,
                    RefreshAsync = () =>
                    {
                        refreshes++;
                        return Task.CompletedTask;
                    }
                }, Substitute.For<ILoggerService>()))
            {
                Invalidate(UserSession.Current.AccountSessionVersion);

                await subscription.RefreshActiveViewAsync();

                Assert.That(refreshes, Is.Zero);
            }
        }

        [Test]
        public void InvalidateSession_RevokedSession_StopsSubscriptionImmediately()
        {
            using (var subscription = new AccountAvailabilitySubscription(_friendship,
                new AccountAvailabilityHandlerContext
                {
                    UserSession = UserSession.Current
                }, Substitute.For<ILoggerService>()))
            {
                Invalidate(UserSession.Current.AccountSessionVersion);

                Assert.That(subscription.IsDisposed, Is.True);
            }
        }

        private static void Invalidate(long version)
        {
            UserSession.Current.HasInvalidatedSession(new AccountSessionInvalidatedEventArgs(AccountUserId, version));
        }

        private static void SetNewSession()
        {
            UserSession.Current.SetUser(new UserSessionData
            {
                IdUser = AccountUserId,
                AccountSessionToken = "fixture-social-session"
            });
        }

        private sealed class QueuedContext : SynchronizationContext
        {
            private readonly Queue<Action> _callbacks = new Queue<Action>();

            public override void Post(SendOrPostCallback callback, object state)
            {
                _callbacks.Enqueue(() => callback(state));
            }

            internal void Drain()
            {
                while (_callbacks.Any())
                {
                    _callbacks.Dequeue()();
                }
            }
        }
    }
}
