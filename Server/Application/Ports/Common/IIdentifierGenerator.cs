using System;

namespace Application.Ports
{
    /// <summary>Generates unique correlation and entity identifiers for application workflows.</summary>
    public interface IIdentifierGenerator
    {
        Guid GenerateGuid();
    }
}
