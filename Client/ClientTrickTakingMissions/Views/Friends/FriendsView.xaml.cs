using System;
using System.Windows;
using System.Windows.Controls;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the friends sidebar control.
    /// Reusable view dynamically embedded in GameMenu and Lobby.
    /// </summary>
    public partial class FriendsView : UserControl
    {
        private const string ViewModelFactoryPropertyName = "ViewModelFactory";

        /// <summary>
        /// Identifies the <see cref="IsInLobby"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsInLobbyProperty =
            DependencyProperty.Register(nameof(IsInLobby), typeof(bool), typeof(FriendsView),
                new PropertyMetadata(false, OnIsInLobbyChanged));

        /// <summary>
        /// Identifies the inherited ViewModel factory that the hosting page shares with this view.
        /// XAML creates this view without constructor arguments, so the composition root assigns it to the page.
        /// </summary>
        public static readonly DependencyProperty ViewModelFactoryProperty =
            DependencyProperty.RegisterAttached(ViewModelFactoryPropertyName, typeof(Func<FriendsViewModel>),
                typeof(FriendsView), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

        private FriendsViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendsView"/> class.
        /// </summary>
        public FriendsView()
        {
            InitializeComponent();

            Loaded += OnFriendsLoaded;
            Unloaded += OnFriendsUnloaded;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this view is embedded in the Lobby screen.
        /// </summary>
        public bool IsInLobby
        {
            get => (bool)GetValue(IsInLobbyProperty);
            set => SetValue(IsInLobbyProperty, value);
        }

        public static Func<FriendsViewModel> GetViewModelFactory(DependencyObject element)
        {
            return (Func<FriendsViewModel>)element.GetValue(ViewModelFactoryProperty);
        }

        public static void SetViewModelFactory(DependencyObject element, Func<FriendsViewModel> viewModelFactory)
        {
            element.SetValue(ViewModelFactoryProperty, viewModelFactory);
        }

        private void OnFriendsLoaded(object sender, RoutedEventArgs e)
        {
            Func<FriendsViewModel> createViewModel = GetViewModelFactory(this);
            if (_viewModel == null && createViewModel != null)
            {
                _viewModel = createViewModel();
                _viewModel.IsInLobby = IsInLobby;
                DataContext = _viewModel;
            }
        }

        private void OnFriendsUnloaded(object sender, RoutedEventArgs e)
        {
            _viewModel?.Dispose();
            _viewModel = null;
            DataContext = null;
        }

        private static void OnIsInLobbyChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            if (dependencyObject is FriendsView friendsView && e.NewValue is bool isInLobby &&
                friendsView._viewModel != null)
            {
                friendsView._viewModel.IsInLobby = isInLobby;
            }
        }
    }
}
