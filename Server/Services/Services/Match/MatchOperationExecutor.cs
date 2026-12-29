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
        private const string MatchOperationFailedTemplate = "Match operation failed with reason {FailureReason}.";

        private readonly ILoggerService _logger;

        internal MatchOperationExecutor(ILoggerService logger)
        {
            _logger = logger;
        }

        internal TResult Execute<TResult>(Func<TResult> matchOperation, MatchAccessFailureReason failureReason)
        {
            TResult operationResult;
            try
            {
                operationResult = matchOperation();
            }
            catch (ArgumentException ex)
            {
                throw CreateOperationUnavailableFault(ex, failureReason);
            }
            catch (InvalidOperationException ex)
            {
                throw CreateOperationUnavailableFault(ex, failureReason);
            }
            catch (CryptographicException ex)
            {
                throw CreateOperationUnavailableFault(ex, failureReason);
            }

            return operationResult;
        }

        private FaultException<MatchAccessFault> CreateOperationUnavailableFault(Exception failure,
            MatchAccessFailureReason failureReason)
        {
            _logger.Error(failure, MatchOperationFailedTemplate, failureReason);
            return new FaultException<MatchAccessFault>(new MatchAccessFault { FailureReason = failureReason },
                new FaultReason(MatchOperationUnavailableFaultReason));
        }
    }
}
