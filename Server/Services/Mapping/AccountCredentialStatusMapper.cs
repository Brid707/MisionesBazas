using System.Collections.Generic;
using Services.DataContracts;
using AppModels = Application.Models;

namespace Services.Mapping
{
    internal static class AccountCredentialStatusMapper
    {
        private static readonly IReadOnlyDictionary<AppModels.AccountCredentialStatus, AccountCredentialStatus>
            StatusesByApplication = new Dictionary<AppModels.AccountCredentialStatus, AccountCredentialStatus>
            {
                { AppModels.AccountCredentialStatus.Unavailable, AccountCredentialStatus.Unavailable },
                { AppModels.AccountCredentialStatus.ChallengeIssued, AccountCredentialStatus.ChallengeIssued },
                { AppModels.AccountCredentialStatus.CodeConfirmed, AccountCredentialStatus.CodeConfirmed },
                { AppModels.AccountCredentialStatus.EmailVerified, AccountCredentialStatus.EmailVerified },
                { AppModels.AccountCredentialStatus.PasswordUpdated, AccountCredentialStatus.PasswordUpdated },
                { AppModels.AccountCredentialStatus.InvalidInput, AccountCredentialStatus.InvalidInput },
                { AppModels.AccountCredentialStatus.AccountUnavailable, AccountCredentialStatus.AccountUnavailable },
                { AppModels.AccountCredentialStatus.RetryLater, AccountCredentialStatus.RetryLater },
                { AppModels.AccountCredentialStatus.InvalidCode, AccountCredentialStatus.InvalidCode },
                { AppModels.AccountCredentialStatus.CodeExpired, AccountCredentialStatus.CodeExpired },
                { AppModels.AccountCredentialStatus.AttemptsExceeded, AccountCredentialStatus.AttemptsExceeded },
                { AppModels.AccountCredentialStatus.CodeUnavailable, AccountCredentialStatus.CodeUnavailable },
                { AppModels.AccountCredentialStatus.NotAllowed, AccountCredentialStatus.NotAllowed },
                {
                    AppModels.AccountCredentialStatus.PasswordUpdateUnconfirmed,
                    AccountCredentialStatus.PasswordUpdateUnconfirmed
                }
            };

        internal static AccountCredentialStatus MapStatus(AppModels.AccountCredentialStatus applicationStatus)
        {
            return ContractEnumMapper.MapEnum(applicationStatus, StatusesByApplication);
        }
    }
}
