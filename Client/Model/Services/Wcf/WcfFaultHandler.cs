using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>
    /// Centralizes structured WCF fault logging, channel cleanup, and connection error notification.
    /// </summary>
    internal sealed class WcfFaultHandler : IWcfFaultHandler
    {
        private const string EndpointNotFoundLogTemplate = "WCF endpoint not found during {OperationName}.";
        private const string TimeoutLogTemplate = "WCF request timed out during {OperationName}.";
        private const string CommunicationLogTemplate = "WCF communication fault during {OperationName}.";

        private static readonly IReadOnlyDictionary<AuthenticationErrorType, string> FaultLogTemplates =
            new Dictionary<AuthenticationErrorType, string>
            {
                { AuthenticationErrorType.ConnectionFailed, EndpointNotFoundLogTemplate },
                { AuthenticationErrorType.Timeout, TimeoutLogTemplate },
                { AuthenticationErrorType.CommunicationError, CommunicationLogTemplate }
            };

        private readonly ILoggerService _logger;
        private readonly Action<AuthenticationErrorType> _connectionErrorNotifier;
        private readonly Func<FaultException, bool> _handleServiceFault;

        public WcfFaultHandler(ILoggerService logger, Action<AuthenticationErrorType> connectionErrorNotifier)
            : this(logger, connectionErrorNotifier, null)
        {
        }

        public WcfFaultHandler(ILoggerService logger, Action<AuthenticationErrorType> connectionErrorNotifier,
            Func<FaultException, bool> handleServiceFault)
        {
            _logger = logger;
            _connectionErrorNotifier = connectionErrorNotifier;
            _handleServiceFault = handleServiceFault;
        }

        /// <inheritdoc />
        public Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> operation, string operationName)
        {
            return ExecuteAndCloseOnFaultAsync(operation, operationName, () => null);
        }

        /// <inheritdoc />
        public async Task<TResult> ExecuteAndCloseOnFaultAsync<TResult>(Func<Task<TResult>> operation,
            string operationName, Func<ICommunicationObject> channelAccessor)
        {
            TResult result = default(TResult);
            try
            {
                result = await operation();
            }
            catch (TimeoutException ex)
            {
                ReportFaultAndClose(ex, operationName, channelAccessor());
            }
            catch (FaultException ex)
            {
                if (_handleServiceFault == null || !_handleServiceFault(ex))
                {
                    ReportFaultAndClose(ex, operationName, channelAccessor());
                }
                // A recognized authorization rejection invalidates local state instead of simulating a network fault.
            }
            catch (CommunicationException ex)
            {
                ReportFaultAndClose(ex, operationName, channelAccessor());
            }

            return result;
        }

        public void ReportFault(CommunicationException exception, string operationName)
        {
            AuthenticationErrorType errorType = ResolveCommunicationErrorType(exception);
            string logTemplate = FaultLogTemplates[errorType];
            _logger.Error(exception, logTemplate, operationName);
            _connectionErrorNotifier(errorType);
        }

        public void ReportFault(TimeoutException exception, string operationName)
        {
            _logger.Error(exception, TimeoutLogTemplate, operationName);
            _connectionErrorNotifier(AuthenticationErrorType.Timeout);
        }

        public void ReportFaultAndClose(CommunicationException exception, string operationName,
            ICommunicationObject channel)
        {
            GameChannelCloser.CloseChannel(channel, _logger);
            ReportFault(exception, operationName);
        }

        public void ReportFaultAndClose(TimeoutException exception, string operationName,
            ICommunicationObject channel)
        {
            GameChannelCloser.CloseChannel(channel, _logger);
            ReportFault(exception, operationName);
        }

        private static AuthenticationErrorType ResolveCommunicationErrorType(CommunicationException exception)
        {
            AuthenticationErrorType errorType = AuthenticationErrorType.CommunicationError;

            if (exception is EndpointNotFoundException)
            {
                errorType = AuthenticationErrorType.ConnectionFailed;
            }

            return errorType;
        }
    }
}
