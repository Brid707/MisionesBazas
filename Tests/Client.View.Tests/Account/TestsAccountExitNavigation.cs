using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

using Model.Services;
using Model.Session;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions;
using View.Services;
using View.Views;
using ViewModel.Constants;
using ViewModel.Services;
using ViewModel.ViewModels;

namespace Client.View.Tests
{
    [TestFixture]
    [NonParallelizable]
    [SingleThreaded]
    [Apartment(ApartmentState.STA)]
    public sealed class TestsAccountExitNavigation
    {
        [Test]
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

        [Test]
        public void GoBack_ProfilePhotoChanged_ReactivatesMenuPhoto()
        {
            Application application = Application.Current ?? new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            EnsureMenuResources(application);
            IUserSession userSession = Substitute.For<IUserSession>();
            userSession.CurrentUser.Returns(new UserSessionData
            {
                IdUser = 26,
                Username = "FixturePlayer"
            });
            userSession.EnsureActiveUserId().Returns(26);
            var services = new ViewModelUiServices(Substitute.For<INavigationService>(),
                Substitute.For<IDialogService>(), NullLoggerService.Instance)
            {
                UserSession = userSession
            };
            byte[] initialPhoto = CreatePhotoBytes(0);
            byte[] updatedPhoto = CreatePhotoBytes(255);
            IProfileImageCache cache = Substitute.For<IProfileImageCache>();
            cache.LoadProfileImageAsync(26).Returns(Task.FromResult(initialPhoto));
            var model = new GameMenuViewModel(services, Substitute.For<ILobbySession>(),
                Substitute.For<IFriendshipSession>());
            model.ConfigureProfileImages(cache);
            var frame = new Frame
            {
                JournalOwnership = System.Windows.Navigation.JournalOwnership.OwnsJournal
            };
            var window = new Window
            {
                Content = frame,
                ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -3000,
                Top = -3000,
                Width = 1365,
                Height = 768
            };
            try
            {
                frame.Navigate(new GameMenuPage(model));
                window.Show();
                window.Dispatcher.Invoke(new Action(CompleteDispatcherTurn), DispatcherPriority.ApplicationIdle);
                frame.Navigate(new Page());
                window.Dispatcher.Invoke(new Action(CompleteDispatcherTurn), DispatcherPriority.ApplicationIdle);
                cache.LoadProfileImageAsync(26).Returns(Task.FromResult(updatedPhoto));
                cache.ProfileImageChanged += Raise.EventWith(new ProfileImageChangedEventArgs(26));

                frame.GoBack();
                window.Dispatcher.Invoke(new Action(CompleteDispatcherTurn), DispatcherPriority.ApplicationIdle);

                Assert.That(model.CurrentPlayerProfileImage?.ProfileImageBytes, Is.EqualTo(updatedPhoto));
            }
            finally
            {
                window.Close();
                model.Dispose();
            }
        }

        private static void EnsureMenuResources(Application application)
        {
            if (!application.Resources.Contains("CardStripDecorationStyle"))
            {
                string[] themes =
                {
                    "Colors", "ProfileImages", "PlayerProfileStyles", "AccountCredentialStyles", "GameBranding"
                };
                foreach (string theme in themes)
                {
                    application.Resources.MergedDictionaries.Add(new ResourceDictionary
                    {
                        Source = new Uri("pack://application:,,,/View;component/Themes/" + theme + ".xaml")
                    });
                }
            }
        }

        private static byte[] CreatePhotoBytes(byte blueChannel)
        {
            byte[] photoBytes;
            byte[] pixels =
            {
                blueChannel, 0, 0, 255
            };
            BitmapSource bitmap = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, pixels, 4);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                photoBytes = stream.ToArray();
            }

            return photoBytes;
        }

        private static void CompleteDispatcherTurn()
        {
        }
    }
}
