using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

using ViewModel.ViewModels;

namespace View.Controls
{
    /// <summary>Adapts the non-bindable PasswordBox value only; verification belongs to the ViewModel/server.</summary>
    public partial class EmailChallengeView : UserControl
    {
        public EmailChallengeView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnControlLoaded;
            Unloaded += OnControlUnloaded;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is EmailChallengeViewModel previous)
            {
                previous.PropertyChanged -= OnModelPropertyChanged;
            }

            if (e.NewValue is EmailChallengeViewModel current)
            {
                current.PropertyChanged += OnModelPropertyChanged;
            }
        }

        private void OnControlLoaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is EmailChallengeViewModel current)
            {
                current.PropertyChanged -= OnModelPropertyChanged;
                current.PropertyChanged += OnModelPropertyChanged;
            }
        }

        private void OnControlUnloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is EmailChallengeViewModel current)
            {
                current.PropertyChanged -= OnModelPropertyChanged;
            }
        }

        private void OnModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is EmailChallengeViewModel current)
            {
                if (e.PropertyName == nameof(current.VerificationCode) && string.IsNullOrEmpty(
                    current.VerificationCode))
                {
                    VerificationCodePasswordBox.Clear();
                }
            }
        }

        private void OnVerificationCodeChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is EmailChallengeViewModel viewModel)
            {
                viewModel.VerificationCode = VerificationCodePasswordBox.Password;
            }
        }
    }
}
