using System;
using Application.Ports;

namespace Infrastructure.Gameplay
{
    /// <summary>Provides standard GUID generation for runtime use cases.</summary>
    public sealed class GuidIdentifierGenerator : IIdentifierGenerator
    {
        public Guid GenerateGuid()
        {
            return Guid.NewGuid();
        }
    }
}
