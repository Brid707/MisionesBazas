using System;
using System.Windows;
using System.Windows.Input;
using ViewModel.ViewModels;

namespace View.Views
{
    /// <summary>Interaction logic for the card skins selection view.</summary>
    public partial class CardSkinsWindow : Window
    {
        private readonly CardSkinsViewModel _viewModel;

        /// <summary>Initializes a new instance of the <see cref="CardSkinsWindow"/> class.</summary>
        /// <param name="viewModel">The ViewModel instance to bind to this dialog.</param>
        public CardSkinsWindow(CardSkinsViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
            Loaded += OnCardSkinsLoaded;
            Closed += OnCardSkinsClosed;
        }

        private void OnCardSkinsLoaded(object sender, RoutedEventArgs e)
        {
            _viewModel.LoadSkinsCommand.Execute(null);
        }

        private void OnCloseRequested(object sender, EventArgs e)
        {
            Close();
        }

        private void OnCardSkinsClosed(object sender, EventArgs e)
        {
            _viewModel.Dispose();
        }

        private void OnWindowMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
