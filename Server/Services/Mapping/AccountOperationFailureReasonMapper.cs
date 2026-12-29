using System.Collections.Generic;
using Services.DataContracts;
using AppModels = Application.Models;

namespace Services.Mapping
{
    internal static class AccountOperationFailureReasonMapper
    {
        private static readonly IReadOnlyDictionary<AppModels.AccountOperationFailureReason,
            AccountOperationFailureReason> ReasonsByApplication =
            new Dictionary<AppModels.AccountOperationFailureReason, AccountOperationFailureReason>
            {
                { AppModels.AccountOperationFailureReason.None, AccountOperationFailureReason.None },
                {
                    AppModels.AccountOperationFailureReason.ValidationFailed,
                    AccountOperationFailureReason.ValidationFailed
                },
                {
                    AppModels.AccountOperationFailureReason.EmailAlreadyRegistered,
                    AccountOperationFailureReason.EmailAlreadyRegistered
                },
                {
                    AppModels.AccountOperationFailureReason.UsernameAlreadyRegistered,
                    AccountOperationFailureReason.UsernameAlreadyRegistered
                },
                {
                    AppModels.AccountOperationFailureReason.EmailPermanentlyBlocked,
                    AccountOperationFailureReason.EmailPermanentlyBlocked
                },
                {
                    AppModels.AccountOperationFailureReason.PersistenceFailure,
                    AccountOperationFailureReason.PersistenceFailure
                }
            };

        internal static AccountOperationFailureReason MapFailureReason(
            AppModels.AccountOperationFailureReason applicationFailureReason)
        {
            return ContractEnumMapper.MapEnum(applicationFailureReason, ReasonsByApplication);
        }
    }
}
