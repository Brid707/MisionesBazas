using System;
using System.Windows;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>
    /// Interaction logic for managing pending and sent friend requests.
    /// </summary>
    public partial class ManageFriendRequestWindow : Window
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ManageFriendRequestWindow"/> class.
        /// </summary>
        /// <param name="viewModel">The injected friend request ViewModel.</param>
        public ManageFriendRequestWindow(ManageFriendRequestViewModel viewModel)
        {
            InitializeComponent();
            viewModel.CloseRequested += OnCloseRequested;
            DataContext = viewModel;
            Closed += (sender, args) => viewModel.Dispose();
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
        }
    }
}
