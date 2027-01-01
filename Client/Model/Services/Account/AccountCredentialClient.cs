using System;
using System.Collections.Generic;
using System.Configuration;
using System.Security;
using System.Security.Cryptography;
using System.ServiceModel;
using System.ServiceModel.Security;
using System.Threading;
using System.Threading.Tasks;

using Model.AccountCredentialService;
using TrickTakingMissions.Logging.Abstractions.Ports;
using AccountCredentialSubmissionContract = Model.AccountCredentialService.AccountCredentialSubmission;

namespace Model.Services
{
    /// <summary>Uses the protected credential endpoint and never automatically resends a submitted mutation.</summary>
    public sealed class AccountCredentialClient : IAccountCredentialClient
    {
        private const string EndpointConfigurationName = "AccountCredentialEndpoint";
        private const string ConfigurationStage = "Configuration";
        private const string OpeningStage = "ChannelOpening";
        private const string SubmittedStage = "Submitted";
        private const string ConfigurationFailureMessage = "The account credential channel configuration is invalid.";
        private const string RequestFailureTemplate =
            "Account credential request failed: {FailureCategory}, {Operation}, {Stage}.";
        private static readonly IReadOnlyDictionary<AccountCredentialStatus, AccountCredentialClientStatus>
            ClientStatusesByWireStatus = new Dictionary<AccountCredentialStatus, AccountCredentialClientStatus>
            {
                { AccountCredentialStatus.Unavailable, AccountCredentialClientStatus.Unavailable },
                { AccountCredentialStatus.ChallengeIssued, AccountCredentialClientStatus.ChallengeIssued },
                { AccountCredentialStatus.CodeConfirmed, AccountCredentialClientStatus.CodeConfirmed },
                { AccountCredentialStatus.EmailVerified, AccountCredentialClientStatus.EmailVerified },
                { AccountCredentialStatus.PasswordUpdated, AccountCredentialClientStatus.PasswordUpdated },
                { AccountCredentialStatus.InvalidInput, AccountCredentialClientStatus.InvalidInput },
                { AccountCredentialStatus.AccountUnavailable, AccountCredentialClientStatus.AccountUnavailable },
                { AccountCredentialStatus.RetryLater, AccountCredentialClientStatus.RetryLater },
                { AccountCredentialStatus.InvalidCode, AccountCredentialClientStatus.InvalidCode },
                { AccountCredentialStatus.CodeExpired, AccountCredentialClientStatus.CodeExpired },
                { AccountCredentialStatus.AttemptsExceeded, AccountCredentialClientStatus.AttemptsExceeded },
                { AccountCredentialStatus.CodeUnavailable, AccountCredentialClientStatus.CodeUnavailable },
                { AccountCredentialStatus.NotAllowed, AccountCredentialClientStatus.NotAllowed },
                {
                    AccountCredentialStatus.PasswordUpdateUnconfirmed,
                    AccountCredentialClientStatus.PasswordUpdateUnconfirmed
                }
            };

        private readonly ILoggerService _logger;
        private readonly Func<AccountCredentialRequestContext, IAccountCredentialService> _createService;

        public AccountCredentialClient(ILoggerService logger) : this(logger, CreateConfiguredService)
        {
        }

        internal AccountCredentialClient(ILoggerService logger,
            Func<AccountCredentialRequestContext, IAccountCredentialService> createService)
        {
            _logger = logger;
            _createService = createService;
        }

        public Task<AccountCredentialResult> ExecuteAsync(AccountCredentialOperation operation,
            AccountCredentialSubmission submission)
        {
            return ExecuteAsync(operation, submission, CancellationToken.None);
        }

        public Task<AccountCredentialResult> ExecuteAsync(AccountCredentialOperation operation,
            AccountCredentialSubmission submission, CancellationToken cancellationToken)
        {
            var request = new AccountCredentialRequestContext(operation, submission, cancellationToken);
            return Task.Run(() => Execute(request), cancellationToken);
        }

        private AccountCredentialResult Execute(AccountCredentialRequestContext request)
        {
            IClientChannel channel = null;
            var notice = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.Unavailable
            };
            request.Stage = ConfigurationStage;
            try
            {
                request.CancellationToken.ThrowIfCancellationRequested();
                IAccountCredentialService service = _createService(request);
                channel = (IClientChannel)service;
                using (request.CancellationToken.Register(channel.Abort))
                {
                    request.Stage = OpeningStage;
                    channel.Open();
                    request.CancellationToken.ThrowIfCancellationRequested();
                    request.Stage = SubmittedStage;
                    notice = ExecuteSubmittedRequest(service, request.Operation, request.Submission);
                }
            }
            catch (SecurityNegotiationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Security, request);
            }
            catch (EndpointNotFoundException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, request);
            }
            catch (CommunicationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, request);
            }
            catch (TimeoutException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Timeout, request);
            }
            catch (ConfigurationErrorsException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, request);
            }
            catch (UriFormatException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, request);
            }
            catch (ArgumentException) when (request.Stage == ConfigurationStage)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, request);
            }
            catch (SecurityException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, request);
            }
            catch (CryptographicException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, request);
            }
            catch (InvalidOperationException) when (request.Stage == ConfigurationStage)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, request);
            }
            catch (InvalidOperationException) when (channel != null && channel.State != CommunicationState.Opened)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, request);
            }
            finally
            {
                GameChannelCloser.CloseChannel(channel, _logger);
                GameChannelCloser.CloseChannel(request.Factory, _logger);
            }
            request.CancellationToken.ThrowIfCancellationRequested();
            return notice;
        }

        private static IAccountCredentialService CreateConfiguredService(AccountCredentialRequestContext request)
        {
            IAccountCredentialService service;
            try
            {
                EndpointAddress address = ServerEndpointConfig.BuildEndpointAddress(
                    ServerEndpointConfig.AccountCredentialServicePath);
                request.Factory = new ChannelFactory<IAccountCredentialService>(EndpointConfigurationName, address);
                service = request.Factory.CreateChannel();
            }
            catch (InvalidOperationException ex)
            {
                throw new ConfigurationErrorsException(ConfigurationFailureMessage, ex);
            }
            return service;
        }

        private AccountCredentialResult CreateFailure(AccountCredentialClientFailure failure,
            AccountCredentialRequestContext request)
        {
            request.CancellationToken.ThrowIfCancellationRequested();
            _logger.Warning(RequestFailureTemplate, failure, request.Operation, request.Stage);
            AccountCredentialClientStatus status = ResolveConnectionStatus(failure);
            if (request.Stage == SubmittedStage)
            {
                switch (request.Operation)
                {
                    case AccountCredentialOperation.RegisterPendingAccount:
                        status = AccountCredentialClientStatus.RegistrationUnconfirmed;
                        break;
                    case AccountCredentialOperation.ConfirmRegistrationEmail:
                        status = AccountCredentialClientStatus.EmailVerificationUnconfirmed;
                        break;
                    case AccountCredentialOperation.ResetPassword:
                    case AccountCredentialOperation.ChangeOwnPassword:
                        status = AccountCredentialClientStatus.PasswordUpdateUnconfirmed;
                        break;
                }
            }
            return new AccountCredentialResult
            {
                Status = status
            };
        }

        private static AccountCredentialClientStatus ResolveConnectionStatus(AccountCredentialClientFailure failure)
        {
            AccountCredentialClientStatus status;
            switch (failure)
            {
                case AccountCredentialClientFailure.Timeout:
                    status = AccountCredentialClientStatus.ConnectionTimeout;
                    break;
                case AccountCredentialClientFailure.Configuration:
                    status = AccountCredentialClientStatus.ClientConfigurationInvalid;
                    break;
                default:
                    status = AccountCredentialClientStatus.ConnectionFailed;
                    break;
            }
            return status;
        }

        internal AccountCredentialResult ExecuteSubmittedRequest(IAccountCredentialService service,
            AccountCredentialOperation operation, AccountCredentialSubmission submission)
        {
            AccountCredentialNotice notice = Invoke(service, operation, MapSubmission(submission));
            AccountCredentialResult result = MapNotice(notice);
            if (notice == null && operation == AccountCredentialOperation.ConfirmRegistrationEmail)
            {
                result.Status = AccountCredentialClientStatus.EmailVerificationUnconfirmed;
            }
            else if (IsPasswordUpdate(operation) &&
                (notice == null || !ClientStatusesByWireStatus.ContainsKey(notice.Status)))
            {
                result.Status = AccountCredentialClientStatus.PasswordUpdateUnconfirmed;
            }
            return result;
        }

        private static bool IsPasswordUpdate(AccountCredentialOperation operation)
        {
            return operation == AccountCredentialOperation.ResetPassword ||
                operation == AccountCredentialOperation.ChangeOwnPassword;
        }

        private static AccountCredentialResult MapNotice(AccountCredentialNotice notice)
        {
            var result = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.Unavailable
            };
            if (notice != null)
            {
                AccountCredentialClientStatus mappedStatus =
                    ClientStatusesByWireStatus.TryGetValue(notice.Status, out AccountCredentialClientStatus status)
                        ? status
                        : AccountCredentialClientStatus.Unavailable;
                result = new AccountCredentialResult
                {
                    Status = mappedStatus,
                    ChallengeId = notice.ChallengeId,
                    MaskedEmail = notice.MaskedEmail,
                    PasswordResetAuthorizationToken = notice.PasswordResetAuthorizationToken,
                    NextResendAllowedAtUtc = notice.NextResendAllowedAtUtc
                };
            }
            return result;
        }

        private static AccountCredentialSubmissionContract MapSubmission(AccountCredentialSubmission submission)
        {
            return new AccountCredentialSubmissionContract
            {
                Email = submission.Email,
                Username = submission.Username,
                CurrentPassword = submission.CurrentPassword,
                NewPassword = submission.NewPassword,
                EmailCultureName = submission.EmailCultureName,
                ChallengeId = submission.ChallengeId,
                VerificationCode = submission.VerificationCode,
                PasswordResetAuthorizationToken = submission.PasswordResetAuthorizationToken,
                AccountSessionToken = submission.AccountSessionToken
            };
        }

        private static AccountCredentialNotice Invoke(IAccountCredentialService service,
            AccountCredentialOperation operation, AccountCredentialSubmissionContract submission)
        {
            AccountCredentialNotice notice;
            switch (operation)
            {
                case AccountCredentialOperation.RegisterPendingAccount:
                    notice = service.RegisterPendingAccount(submission);
                    break;
                case AccountCredentialOperation.RequestRegistrationVerification:
                    notice = service.RequestRegistrationVerification(submission);
                    break;
                case AccountCredentialOperation.RequestPasswordRecovery:
                    notice = service.RequestPasswordRecovery(submission);
                    break;
                case AccountCredentialOperation.ResendRegistrationCode:
                    notice = service.ResendRegistrationCode(submission);
                    break;
                case AccountCredentialOperation.ResendRecoveryCode:
                    notice = service.ResendRecoveryCode(submission);
                    break;
                case AccountCredentialOperation.ConfirmRegistrationEmail:
                    notice = service.ConfirmRegistrationEmail(submission);
                    break;
                case AccountCredentialOperation.ConfirmRecoveryCode:
                    notice = service.ConfirmRecoveryCode(submission);
                    break;
                case AccountCredentialOperation.ResetPassword:
                    notice = service.ResetPassword(submission);
                    break;
                case AccountCredentialOperation.ChangeOwnPassword:
                    notice = service.ChangeOwnPassword(submission);
                    break;
                default:
                    notice = new AccountCredentialNotice
                    {
                        Status = AccountCredentialStatus.InvalidInput
                    };
                    break;
            }

            return notice;
        }
    }
}
