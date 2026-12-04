using System.Windows;
using System.Windows.Controls;

using View.Composition;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for the friends sidebar control.
    /// Reusable view dynamically embedded in GameMenu and Lobby.
    /// </summary>
    public partial class FriendsView : UserControl
    {
        /// <summary>
        /// Identifies the <see cref="IsInLobby"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsInLobbyProperty =
            DependencyProperty.Register(
                nameof(IsInLobby),
                typeof(bool),
                typeof(FriendsView),
                new PropertyMetadata(false, OnIsInLobbyChanged));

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

        private void OnFriendsLoaded(object sender, RoutedEventArgs e)
        {
            if (_viewModel == null && ClientCompositionRoot.Current != null)
            {
                _viewModel = ClientCompositionRoot.Current.CreateFriendsViewModel();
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

        private static void OnIsInLobbyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FriendsView friendsView && e.NewValue is bool isInLobby && friendsView._viewModel != null)
            {
                friendsView._viewModel.IsInLobby = isInLobby;
            }
        }
    }
}
