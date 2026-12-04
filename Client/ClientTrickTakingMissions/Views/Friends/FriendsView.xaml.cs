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

        private readonly FriendsViewModel _viewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="FriendsView"/> class.
        /// </summary>
        public FriendsView()
        {
            InitializeComponent();

            if (ClientCompositionRoot.Current != null)
            {
                _viewModel = ClientCompositionRoot.Current.CreateFriendsViewModel();
                DataContext = _viewModel;
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether this view is embedded in the Lobby screen.
        /// </summary>
        public bool IsInLobby
        {
            get => (bool)GetValue(IsInLobbyProperty);
            set => SetValue(IsInLobbyProperty, value);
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
