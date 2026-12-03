using System;

using Application.Ports;
using Domain;

namespace Infrastructure.Gameplay
{
    /// <summary>Generates lobby codes backed by a synchronized random generator.</summary>
    public sealed class RandomLobbyCodeGenerator : ILobbyCodeGenerator
    {
        private readonly Random _randomGenerator = new Random();
        private readonly object _syncRoot = new object();

        public string GenerateCode()
        {
            string generatedCode;
            lock (_syncRoot)
            {
                generatedCode = LobbyCodeRules.GenerateCode(_randomGenerator.Next);
            }

            return generatedCode;
        }
    }
}
