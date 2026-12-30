using Model.GameServices;

namespace ViewModel.Constants
{
    /// <summary>
    /// Maps lobby entry failure reasons to localized dialog message codes.
    /// </summary>
    internal static class LobbyFailureMessageMapper
    {
        /// <summary>Resolves the dialog message code for a rejected lobby join attempt.</summary>
        /// <param name="failureReason">The typed rejection reason returned by the server.</param>
        /// <returns>The <see cref="MessageCode"/> matching the lobby rejection reason.</returns>
        public static int ResolveEntryRejectionCode(LobbyFailureReason failureReason)
        {
            int messageCode;
            switch (failureReason)
            {
                case LobbyFailureReason.LobbyFull:
                    messageCode = MessageCode.EnterGameCodeLobbyAlreadyFull;
                    break;
                case LobbyFailureReason.LobbyInProgress:
                    messageCode = MessageCode.LobbyMatchInProgress;
                    break;
                case LobbyFailureReason.KickedParticipantReentryDenied:
                    messageCode = MessageCode.LobbyKickedParticipantReentryDenied;
                    break;
                default:
                    messageCode = MessageCode.EnterGameCodeInvalidCode;
                    break;
            }

            return messageCode;
        }
    }
}
