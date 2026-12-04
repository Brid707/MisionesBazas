using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using View.Services;
using View.Views;
using ViewModel.Constants;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [NonParallelizable]
    public sealed class TestsAccountExitNavigation
    {
        [Test]
        [Apartment(ApartmentState.STA)]
        public void ReturnHomeAndClearHistory_PrivatePages_RemovesBackNavigation()
        {
            Application application = Application.Current ?? new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            var shell = new MainWindowViewModel(NullLoggerService.Instance, Substitute.For<ILobbySession>(),
                Substitute.For<IUserSession>());
            var window = new MainWindow(shell, new Page(), NullLoggerService.Instance)
            {
                ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -3000,
                Top = -3000
            };
            var frame = (Frame)window.FindName("MainFrame");
            var navigation = new WpfNavigationService(new Dictionary<int, Func<Page>>
            {
                { ViewId.HomeScreen, () => new Page() }
            }, new Dictionary<int, Func<Window>>(), NullLoggerService.Instance);
            try
            {
                window.Show();
                application.Dispatcher.Invoke(new Action(CompleteDispatcherTurn), DispatcherPriority.ApplicationIdle);
                frame.Navigate(new Page());
                application.Dispatcher.Invoke(new Action(CompleteDispatcherTurn), DispatcherPriority.ApplicationIdle);
                if (!frame.CanGoBack)
                {
                    throw new InvalidOperationException(
                        "The fixture must contain private history before account exit.");
                }

                navigation.ReturnHomeAndClearHistory();
                application.Dispatcher.Invoke(new Action(CompleteDispatcherTurn), DispatcherPriority.ApplicationIdle);

                Assert.That(frame.CanGoBack, Is.False);
            }
            finally
            {
                window.Close();
            }
        }
        private static void CompleteDispatcherTurn()
        {
        }
    }
}
