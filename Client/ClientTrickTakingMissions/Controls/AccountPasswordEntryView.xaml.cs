using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

using ViewModel.ViewModels;

namespace View.Controls
{
    /// <summary>Copies PasswordBox input only; never validates credentials or calls SMTP/persistence.</summary>
    public partial class AccountPasswordEntryView : UserControl
    {
        public AccountPasswordEntryView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnControlLoaded;
            Unloaded += OnControlUnloaded;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is AccountPasswordEntryViewModel previous)
            {
                previous.PropertyChanged -= OnModelPropertyChanged;
            }

            if (e.NewValue is AccountPasswordEntryViewModel current)
            {
                current.PropertyChanged += OnModelPropertyChanged;
            }
        }

        private void OnControlLoaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is AccountPasswordEntryViewModel current)
            {
                current.PropertyChanged -= OnModelPropertyChanged;
                current.PropertyChanged += OnModelPropertyChanged;
            }
        }

        private void OnControlUnloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is AccountPasswordEntryViewModel current)
            {
                current.PropertyChanged -= OnModelPropertyChanged;
            }
        }

        private void OnModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is AccountPasswordEntryViewModel current)
            {
                if (e.PropertyName == nameof(current.CurrentPassword) && string.IsNullOrEmpty(current.CurrentPassword))
                {
                    CurrentPasswordBox.Clear();
                }

                if (e.PropertyName == nameof(current.NewPassword) && string.IsNullOrEmpty(current.NewPassword))
                {
                    NewPasswordBox.Clear();
                }

                if (e.PropertyName == nameof(current.ConfirmPassword) && string.IsNullOrEmpty(current.ConfirmPassword))
                {
                    ConfirmPasswordBox.Clear();
                }
            }
        }

        private void OnCurrentPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is AccountPasswordEntryViewModel model)
            {
                model.CurrentPassword = CurrentPasswordBox.Password;
            }
        }

        private void OnNewPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is AccountPasswordEntryViewModel model)
            {
                model.NewPassword = NewPasswordBox.Password;
            }
        }

        private void OnConfirmPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is AccountPasswordEntryViewModel model)
            {
                model.ConfirmPassword = ConfirmPasswordBox.Password;
            }
        }
    }
}
