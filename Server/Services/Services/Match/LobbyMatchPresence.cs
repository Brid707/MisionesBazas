using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using Application.Models;
using Application.Ports;
using Services.Contracts;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    /// <summary>Probes the registered callbacks and records which participants still respond.</summary>
    public sealed class LobbyMatchPresence : IMatchParticipantPresence
    {
        private const string PresenceProbeFailedTemplate =
            "Match presence probe failed. ExceptionType={ExceptionType}.";

        private readonly ILobbyConnectionRegistry _connectionRegistry;
        private readonly ILoggerService _logger;

        public LobbyMatchPresence(ILobbyConnectionRegistry connectionRegistry, ILoggerService logger)
        {
            _connectionRegistry = connectionRegistry;
            _logger = logger;
        }

        public MatchParticipantPresence ReadPresence(MatchPresenceQuery query)
        {
            return _connectionRegistry.ReadPresence(query);
        }

        public bool IsPresenceConfirmed(MatchPresenceQuery query)
        {
            bool hasAllResponses = AreCallbacksResponsive(query);
            MatchParticipantPresence currentPresence = ReadPresence(query);
            return hasAllResponses && currentPresence.MissingParticipantUserIds.Length == 0 &&
                currentPresence.ConnectionVersion == query.ExpectedConnectionVersion;
        }

        public bool IsParticipantResponsive(MatchPresenceQuery query)
        {
            bool hasAllResponses = AreCallbacksResponsive(query);
            MatchParticipantPresence currentPresence = ReadPresence(query);
            return hasAllResponses && currentPresence.MissingParticipantUserIds.Length == 0;
        }

        private bool AreCallbacksResponsive(MatchPresenceQuery query)
        {
            KeyValuePair<int, ILobbyCallback>[] callbacks = _connectionRegistry.GetRoomCallbacks(query.LobbyCode)
                .Where(entry => query.ParticipantUserIds.Contains(entry.Key)).ToArray();
            bool hasAllResponses = callbacks.Length == query.ParticipantUserIds.Length;
            foreach (KeyValuePair<int, ILobbyCallback> entry in callbacks)
            {
                bool hasResponse = IsCallbackConfirmed(query, entry);
                hasAllResponses = hasAllResponses && hasResponse;
            }
            return hasAllResponses;
        }

        private bool IsCallbackConfirmed(MatchPresenceQuery query, KeyValuePair<int, ILobbyCallback> entry)
        {
            bool hasResponse = false;
            IContextChannel channel = entry.Value as IContextChannel;
            if (channel != null && channel.State == CommunicationState.Opened)
            {
                TimeSpan originalTimeout = channel.OperationTimeout;
                try
                {
                    channel.OperationTimeout = TimeSpan.FromMilliseconds(
                        MissionTransitionPolicy.PresenceProbeTimeoutMilliseconds);
                    hasResponse = entry.Value.IsMatchParticipantConnected(query.MatchId, query.MissionAttemptId);
                }
                catch (TimeoutException ex)
                {
                    _logger.Warning(PresenceProbeFailedTemplate, ex.GetType().Name);
                }
                catch (CommunicationException ex)
                {
                    _logger.Warning(PresenceProbeFailedTemplate, ex.GetType().Name);
                }
                finally
                {
                    RestoreCallbackTimeout(channel, originalTimeout);
                }
            }
            _connectionRegistry.RecordProbeResult(query.LobbyCode, entry, hasResponse);
            return hasResponse;
        }

        private void RestoreCallbackTimeout(IContextChannel channel, TimeSpan originalTimeout)
        {
            try
            {
                if (channel.State == CommunicationState.Opened)
                {
                    channel.OperationTimeout = originalTimeout;
                }
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning(PresenceProbeFailedTemplate, ex.GetType().Name);
            }
            catch (CommunicationException ex)
            {
                _logger.Warning(PresenceProbeFailedTemplate, ex.GetType().Name);
            }
        }
    }
}
