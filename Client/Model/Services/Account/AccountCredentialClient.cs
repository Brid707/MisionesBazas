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
                Status = "Unavailable"
            };
            string stage = "Configuration";
            try
            {
                EndpointAddress endpointAddress = new EndpointAddress(
                    ServerEndpointConfig.BuildServiceUri(ServerEndpointConfig.AccountCredentialServicePath));
                factory = new ChannelFactory<IAccountCredentialService>(EndpointConfigurationName, endpointAddress);
                IAccountCredentialService service = factory.CreateChannel();
                channel = (IClientChannel)service;
                stage = "ChannelOpening";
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
                AccountCredentialClientFailure failure = stage == "Configuration"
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
            var notice = new AccountCredentialNotice { Status = "Unavailable" };
            try
            {
                notice = Invoke(service, operation, submission);
            }
            catch (System.ServiceModel.Security.SecurityNegotiationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Security, operation, "Submitted");
            }
            catch (CommunicationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, operation, "Submitted");
            }
            catch (TimeoutException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Timeout, operation, "Submitted");
            }
            catch (InvalidOperationException)
            {
                notice = CreateFailure(AccountCredentialClientFailure.Connection, operation, "Submitted");
            }

            return notice;
        }

        private AccountCredentialNotice CreateFailure(AccountCredentialClientFailure failure,
            AccountCredentialOperation operation, string stage)
        {
            _logger.Warning("Account credential request failed: {FailureCategory}, {Operation}, {Stage}.",
                failure, operation, stage);
            bool isUnconfirmedPasswordUpdate = stage == "Submitted" &&
                (operation == AccountCredentialOperation.ResetPassword ||
                operation == AccountCredentialOperation.ChangeOwnPassword);
            string status = "ConnectionFailed";
            if (failure == AccountCredentialClientFailure.Timeout)
            {
                status = "ConnectionTimeout";
            }
            else if (failure == AccountCredentialClientFailure.Configuration)
            {
                status = "ClientConfigurationInvalid";
            }

            return new AccountCredentialNotice
            {
                Status = isUnconfirmedPasswordUpdate ? "PasswordUpdateUnconfirmed" : status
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
                        Status = "InvalidInput"
                    };
                    break;
            }

            return notice;
        }

    }
}
