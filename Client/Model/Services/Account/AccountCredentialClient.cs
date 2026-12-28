using System;
using System.Configuration;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.AccountCredentialService;
using TrickTakingMissions.Logging.Abstractions.Ports;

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
        private const string StatusUnavailable = "Unavailable";
        private const string StatusConnectionFailed = "ConnectionFailed";
        private const string StatusConnectionTimeout = "ConnectionTimeout";
        private const string StatusClientConfigurationInvalid = "ClientConfigurationInvalid";
        private const string StatusPasswordUpdateUnconfirmed = "PasswordUpdateUnconfirmed";
        private const string StatusInvalidInput = "InvalidInput";

        private readonly ILoggerService _logger;

        public AccountCredentialClient(ILoggerService logger)
        {
            _logger = logger;
        }

        public Task<AccountCredentialNotice> ExecuteAsync(AccountCredentialOperation operation,
            AccountCredentialSubmission submission)
        {
            return Task.Run(() => Execute(operation, submission));
        }

        private AccountCredentialNotice Execute(AccountCredentialOperation operation,
            AccountCredentialSubmission submission)
        {
            ChannelFactory<IAccountCredentialService> factory = null;
            IClientChannel channel = null;
            AccountCredentialNotice notice = new AccountCredentialNotice
            {
                Status = StatusUnavailable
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
                notice = ExecuteSubmittedRequest(service, operation, submission);
            }
            catch (System.ServiceModel.Security.SecurityNegotiationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Security, operation, stage);
            }
            catch (EndpointNotFoundException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, operation, stage);
            }
            catch (CommunicationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, operation, stage);
            }
            catch (TimeoutException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Timeout, operation, stage);
            }
            catch (ConfigurationErrorsException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, operation, stage);
            }
            catch (ArgumentException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Configuration, operation, stage);
            }
            catch (InvalidOperationException)
            {
                AccountCredentialClientFailure failure = stage == StageConfiguration
                    ? AccountCredentialClientFailure.Configuration : AccountCredentialClientFailure.Connection;
                notice = CreateFailure(failure, operation, stage);
            }
            finally
            {
                GameChannelCloser.CloseChannel(channel, _logger);
                GameChannelCloser.CloseChannel(factory, _logger);
            }

            return notice;
        }

        internal AccountCredentialNotice ExecuteSubmittedRequest(IAccountCredentialService service,
            AccountCredentialOperation operation, AccountCredentialSubmission submission)
        {
            var notice = new AccountCredentialNotice { Status = StatusUnavailable };
            try
            {
                notice = Invoke(service, operation, submission);
            }
            catch (System.ServiceModel.Security.SecurityNegotiationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Security, operation, StageSubmitted);
            }
            catch (CommunicationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, operation, StageSubmitted);
            }
            catch (TimeoutException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Timeout, operation, StageSubmitted);
            }
            catch (InvalidOperationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, operation, StageSubmitted);
            }

            return notice;
        }

        private AccountCredentialNotice CreateFailure(AccountCredentialClientFailure failure,
            AccountCredentialOperation operation, string stage)
        {
            _logger.Warning(RequestFailureTemplate, failure, operation, stage);
            bool isUnconfirmedPasswordUpdate = stage == StageSubmitted &&
                (operation == AccountCredentialOperation.ResetPassword ||
                operation == AccountCredentialOperation.ChangeOwnPassword);
            string status = StatusConnectionFailed;
            if (failure == AccountCredentialClientFailure.Timeout)
            {
                status = StatusConnectionTimeout;
            }
            else if (failure == AccountCredentialClientFailure.Configuration)
            {
                status = StatusClientConfigurationInvalid;
            }

            return new AccountCredentialNotice
            {
                Status = isUnconfirmedPasswordUpdate ? StatusPasswordUpdateUnconfirmed : status
            };
        }

        private static AccountCredentialNotice Invoke(IAccountCredentialService service,
            AccountCredentialOperation operation, AccountCredentialSubmission submission)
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
                        Status = StatusInvalidInput
                    };
                    break;
            }

            return notice;
        }
    }
}
