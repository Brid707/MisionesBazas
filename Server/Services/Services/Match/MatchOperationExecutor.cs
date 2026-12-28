using System;
using System.Security.Cryptography;
using System.ServiceModel;
using Services.DataContracts;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Services.Services
{
    /// <summary>
    /// Runs match operations and turns their internal failures into faults that do not expose exception details.
    /// </summary>
    internal sealed class MatchOperationExecutor
    {
        private const string MatchOperationUnavailableFaultReason = "MatchOperationUnavailable";
        private const string MatchOperationFailedTemplate = "Match operation failed with code {FailureCode}.";

        private readonly ILoggerService _logger;

        internal MatchOperationExecutor(ILoggerService logger)
        {
            _logger = logger;
        }

        internal TResult Execute<TResult>(Func<TResult> matchOperation, string failureCode)
        {
            TResult operationResult;
            try
            {
                operationResult = matchOperation();
            }
            catch (ArgumentException ex)
            {
                throw CreateOperationUnavailableFault(ex, failureCode);
            }
            catch (InvalidOperationException ex)
            {
                throw CreateOperationUnavailableFault(ex, failureCode);
            }
            catch (CryptographicException ex)
            {
                throw CreateOperationUnavailableFault(ex, failureCode);
            }

            return operationResult;
        }

        private FaultException<MatchAccessFault> CreateOperationUnavailableFault(Exception failure, string failureCode)
        {
            _logger.Error(failure, MatchOperationFailedTemplate, failureCode);
            return new FaultException<MatchAccessFault>(new MatchAccessFault { FailureCode = failureCode },
                new FaultReason(MatchOperationUnavailableFaultReason));
        }
    }
}
