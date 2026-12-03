using System;

using Application.Models;
using Domain;

namespace Application.Ports
{
    /// <summary>
    /// Persists account moderation state and serializes message processing across server connections.
    /// </summary>
    public interface IChatInfractionRepository
    {
        ChatInfractionRecord ExecuteUnderAccountLock(int accountUserId,
            Func<IChatInfractionTransactionContext, ChatInfractionRecord> transactionOperation);

        ChatAccountInfractionState GetAccountInfractionState(int accountUserId);
    }
}
