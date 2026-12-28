using System;
using System.Windows.Input;
using ViewModel.Base;
using ViewModel.Services;

namespace ViewModel.ViewModels
{
    /// <summary>
    /// ViewModel for managing user selection between available languages (Spanish / English).
    /// </summary>
    public sealed class SelectLanguageViewModel : ViewModelBase
    {
        private const string SpanishCultureCode = "es-MX";
        private const string EnglishCultureCode = "en-US";

        private readonly ILanguageService _languageService;

        /// <summary>
        /// Initializes a new instance of the <see cref="SelectLanguageViewModel"/> class with the language service.
        /// </summary>
        /// <param name="languageService">The language management service.</param>
        public SelectLanguageViewModel(ILanguageService languageService)
        {
            _languageService = languageService;

            SelectSpanishCommand = new RelayCommand(ExecuteSelectSpanish);
            SelectEnglishCommand = new RelayCommand(ExecuteSelectEnglish);
            CloseCommand = new RelayCommand(ExecuteClose);
        }

        /// <summary>
        /// Occurs when the dialog requests to be closed following a selection or cancel action.
        /// </summary>
        public event EventHandler CloseRequested;

        public ICommand SelectSpanishCommand { get; }

        public ICommand SelectEnglishCommand { get; }

        public ICommand CloseCommand { get; }

        private void ExecuteSelectSpanish()
        {
            _languageService.ChangeLanguage(SpanishCultureCode);
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ExecuteSelectEnglish()
        {
            _languageService.ChangeLanguage(EnglishCultureCode);
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ExecuteClose()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
