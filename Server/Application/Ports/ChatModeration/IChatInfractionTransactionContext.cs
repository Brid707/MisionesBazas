using System;
using Application.Models;
using Domain;

namespace Application.Ports
{
    /// <summary>Provides atomic persistence primitives for a single locked chat moderation transaction.</summary>
    public interface IChatInfractionTransactionContext
    {
        DateTime GetCurrentUtcTime();

        ChatAccountInfractionState LoadAccountState(int accountUserId);

        ChatInfractionRecord FindPreviousSubmission(ChatInfractionSubmission chatInfractionSubmission);

        void SaveSubmission(ChatInfractionSubmission chatInfractionSubmission,
            ChatInfractionRecord recordedChatInfraction);

        void SaveSanctionAudit(ChatInfractionSubmission chatInfractionSubmission,
            ChatInfractionRecord recordedChatInfraction);

        void SaveAccountState(int accountUserId, ChatAccountInfractionState accountInfractionState);

        void BlockAccountEmail(int accountUserId);
    }
}
