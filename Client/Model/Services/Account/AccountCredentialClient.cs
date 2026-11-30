using System.Configuration;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
using Model.AccountCredentialService;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>Uses only the configured protected endpoint and never falls back to an unprotected channel.</summary>
    public sealed class AccountCredentialClient : IAccountCredentialClient
    {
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
            try
            {
                factory = new ChannelFactory<IAccountCredentialService>("AccountCredentialEndpoint");
                IAccountCredentialService service = factory.CreateChannel();
                channel = (IClientChannel)service;
                channel.Open();
                notice = ExecuteSubmittedRequest(service, operation, submission);
            }
            catch (CommunicationException)
            {
                LogFailure();
            }
            catch (TimeoutException)
            {
                LogFailure();
            }
            catch (ConfigurationErrorsException)
            {
                LogFailure();
            }
            catch (InvalidOperationException)
            {
                LogFailure();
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
            catch (CommunicationException)
            {
                notice = UnconfirmedSubmission(operation);
            }
            catch (TimeoutException)
            {
                notice = UnconfirmedSubmission(operation);
            }
            catch (InvalidOperationException)
            {
                notice = UnconfirmedSubmission(operation);
            }

            return notice;
        }

        private AccountCredentialNotice UnconfirmedSubmission(AccountCredentialOperation operation)
        {
            _logger.Warning("Account credential response was not confirmed; request will not be resent.");
            bool isPasswordUpdate = operation == AccountCredentialOperation.ResetPassword ||
                operation == AccountCredentialOperation.ChangeOwnPassword;
            return new AccountCredentialNotice
            {
                Status = isPasswordUpdate ? "PasswordUpdateUnconfirmed" : "Unavailable"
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

        private void LogFailure()
        {
            _logger.Warning("Protected account-credential request is unavailable.");
        }
    }
}
