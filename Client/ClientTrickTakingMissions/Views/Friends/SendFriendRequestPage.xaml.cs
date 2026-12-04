using System.Windows.Controls;

using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for sending friend requests to other players.
    /// </summary>
    public partial class SendFriendRequestPage : Page
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SendFriendRequestPage"/> class.
        /// </summary>
        /// <param name="viewModel">The injected send friend request ViewModel.</param>
        public SendFriendRequestPage(SendFriendRequestViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += (sender, args) => viewModel.Activate();
            Unloaded += (sender, args) => viewModel.Dispose();
        }
    }
}
