using System;
using Model.Services;
using Model.Session;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace ViewModel.Services
{
    /// <summary>Groups the credential adapter, dialog port, user session and culture provider.</summary>
    public sealed class AccountCredentialUiContext
    {
        public IAccountCredentialClient Client { get; set; }

        public IAccountCredentialDialogService Dialogs { get; set; }

        public IUserSession UserSession { get; set; }

        public Func<string> GetCultureName { get; set; }

        public ILoggerService Logger { get; set; }
    }
}
