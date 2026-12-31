using System;
using System.Collections.Generic;
using Application.Ports;

namespace Server.Application.Tests
{
    /// <summary>Generates distinct and predictable identifiers and records them in the order of creation.</summary>
    internal sealed class SequentialIdentifierGenerator : IIdentifierGenerator
    {
        private const int IdentifierByteCount = 16;

        private readonly List<Guid> _generatedIdentifiers = new List<Guid>();

        public IReadOnlyList<Guid> GeneratedIdentifiers => _generatedIdentifiers;

        public Guid GenerateGuid()
        {
            byte[] identifierBytes = new byte[IdentifierByteCount];
            BitConverter.GetBytes(_generatedIdentifiers.Count + 1).CopyTo(identifierBytes, 0);
            var identifier = new Guid(identifierBytes);
            _generatedIdentifiers.Add(identifier);
            return identifier;
        }
    }
}
