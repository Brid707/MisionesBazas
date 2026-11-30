using System;
using Model.Services;

namespace ViewModel.Services
{
    /// <summary>Groups the credential adapter, dialog port and current interface-culture provider.</summary>
    public sealed class AccountCredentialUiServices
    {
        public IAccountCredentialClient Client { get; set; }
        public IAccountCredentialDialogs Dialogs { get; set; }
        public Func<string> GetCultureName { get; set; }
    }
}
