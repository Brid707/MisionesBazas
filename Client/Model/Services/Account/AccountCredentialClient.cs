using System;
using System.Collections.Generic;
using System.Configuration;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.AccountCredentialService;
using TrickTakingMissions.Logging.Abstractions.Ports;
using AccountCredentialSubmissionContract = Model.AccountCredentialService.AccountCredentialSubmission;

namespace Model.Services
{
    /// <summary>Uses only the configured protected endpoint and never falls back to an unprotected channel.</summary>
    public sealed class AccountCredentialClient : IAccountCredentialClient
    {
        private const string EndpointConfigurationName = "AccountCredentialEndpoint";
        private const string RequestFailureTemplate =
            "Account credential request failed: {FailureCategory}, {Operation}, {Stage}.";
        private const string StageConfiguration = "Configuration";
        private const string StageChannelOpening = "ChannelOpening";
        private const string StageSubmitted = "Submitted";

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

        public AccountCredentialClient(ILoggerService logger)
        {
            _logger = logger;
        }

        public Task<AccountCredentialResult> ExecuteAsync(AccountCredentialOperation operation,
            AccountCredentialSubmission submission)
        {
            return Task.Run(() => Execute(operation, submission));
        }

        private AccountCredentialResult Execute(AccountCredentialOperation operation,
            AccountCredentialSubmission submission)
        {
            ChannelFactory<IAccountCredentialService> factory = null;
            IClientChannel channel = null;
            var result = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.Unavailable
            };
            string stage = StageConfiguration;
            try
            {
                EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                    ServerEndpointConfig.AccountCredentialServicePath);
                factory = new ChannelFactory<IAccountCredentialService>(EndpointConfigurationName, endpointAddress);
                IAccountCredentialService service = factory.CreateChannel();
                channel = (IClientChannel)service;
                stage = StageChannelOpening;
                channel.Open();
                result = ExecuteSubmittedRequest(service, operation, submission);
            }
            catch (System.ServiceModel.Security.SecurityNegotiationException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Security, operation, stage);
            }
            catch (EndpointNotFoundException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Connection, operation, stage);
            }
            catch (CommunicationException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Connection, operation, stage);
            }
            catch (TimeoutException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Timeout, operation, stage);
            }
            catch (ConfigurationErrorsException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Configuration, operation, stage);
            }
            catch (ArgumentException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Configuration, operation, stage);
            }
            catch (InvalidOperationException)
            {
                AccountCredentialClientFailure failure = stage == StageConfiguration
                    ? AccountCredentialClientFailure.Configuration : AccountCredentialClientFailure.Connection;
                result = CreateFailure(failure, operation, stage);
            }
            finally
            {
                GameChannelCloser.CloseChannel(channel, _logger);
                GameChannelCloser.CloseChannel(factory, _logger);
            }

            return result;
        }

        internal AccountCredentialResult ExecuteSubmittedRequest(IAccountCredentialService service,
            AccountCredentialOperation operation, AccountCredentialSubmission submission)
        {
            var result = new AccountCredentialResult
            {
                Status = AccountCredentialClientStatus.Unavailable
            };
            try
            {
                AccountCredentialNotice notice = Invoke(service, operation, MapSubmission(submission));
                result = MapNotice(notice);
            }
            catch (System.ServiceModel.Security.SecurityNegotiationException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Security, operation, StageSubmitted);
            }
            catch (CommunicationException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Connection, operation, StageSubmitted);
            }
            catch (TimeoutException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Timeout, operation, StageSubmitted);
            }
            catch (InvalidOperationException)
            {
                result = CreateFailure(AccountCredentialClientFailure.Connection, operation, StageSubmitted);
            }

            return result;
        }

        private AccountCredentialResult CreateFailure(AccountCredentialClientFailure failure,
            AccountCredentialOperation operation, string stage)
        {
            _logger.Warning(RequestFailureTemplate, failure, operation, stage);
            bool isUnconfirmedPasswordUpdate = stage == StageSubmitted &&
                (operation == AccountCredentialOperation.ResetPassword ||
                operation == AccountCredentialOperation.ChangeOwnPassword);
            AccountCredentialClientStatus status = ResolveClientFailureStatus(failure);

            return new AccountCredentialResult
            {
                Status = isUnconfirmedPasswordUpdate
                    ? AccountCredentialClientStatus.PasswordUpdateUnconfirmed
                    : status
            };
        }

        private static AccountCredentialClientStatus ResolveClientFailureStatus(AccountCredentialClientFailure failure)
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

        private static AccountCredentialResult MapNotice(AccountCredentialNotice notice)
        {
            if (notice == null)
            {
                return new AccountCredentialResult
                {
                    Status = AccountCredentialClientStatus.Unavailable
                };
            }

            AccountCredentialClientStatus mappedStatus =
                ClientStatusesByWireStatus.TryGetValue(notice.Status, out AccountCredentialClientStatus status)
                    ? status
                    : AccountCredentialClientStatus.Unavailable;

            return new AccountCredentialResult
            {
                Status = mappedStatus,
                ChallengeId = notice.ChallengeId,
                MaskedEmail = notice.MaskedEmail,
                PasswordResetAuthorizationToken = notice.PasswordResetAuthorizationToken,
                NextResendAllowedAtUtc = notice.NextResendAllowedAtUtc
            };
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
