using System.Collections.Generic;
using Services.DataContracts;
using AppModels = Application.Models;

namespace Services.Mapping
{
    internal static class LobbyFailureReasonMapper
    {
        private static readonly IReadOnlyDictionary<AppModels.LobbyFailureReason, LobbyFailureReason>
            ReasonsByApplication = new Dictionary<AppModels.LobbyFailureReason, LobbyFailureReason>
            {
                { AppModels.LobbyFailureReason.None, LobbyFailureReason.None },
                { AppModels.LobbyFailureReason.ValidationFailed, LobbyFailureReason.ValidationFailed },
                { AppModels.LobbyFailureReason.UserNotFound, LobbyFailureReason.UserNotFound },
                { AppModels.LobbyFailureReason.LobbyNotFound, LobbyFailureReason.LobbyNotFound },
                { AppModels.LobbyFailureReason.LobbyFull, LobbyFailureReason.LobbyFull },
                { AppModels.LobbyFailureReason.LobbyInProgress, LobbyFailureReason.LobbyInProgress },
                { AppModels.LobbyFailureReason.HostRequired, LobbyFailureReason.HostRequired },
                {
                    AppModels.LobbyFailureReason.KickedParticipantReentryDenied,
                    LobbyFailureReason.KickedParticipantReentryDenied
                },
                { AppModels.LobbyFailureReason.PersistenceFailure, LobbyFailureReason.PersistenceFailure }
            };

        internal static LobbyFailureReason MapFailureReason(AppModels.LobbyFailureReason applicationFailureReason)
        {
            return ContractEnumMapper.MapEnum(applicationFailureReason, ReasonsByApplication);
        }
    }
}
