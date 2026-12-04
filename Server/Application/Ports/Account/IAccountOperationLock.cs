using System;

namespace Application.Ports
{
    /// <summary>Serializes account lifecycle, credential and lobby admission operations.</summary>
    public interface IAccountOperationLock
    {
        T ExecuteUnderAccountLock<T>(int accountUserId, Func<T> operation);
    }
}
