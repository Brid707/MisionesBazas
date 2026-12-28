using System;
using System.IO;
using System.ServiceModel;
using System.ServiceModel.Description;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Host.Security;
using Infrastructure.Email;
using Infrastructure.Gameplay;
using Persistence.Repository;
using Persistence.Security;
using Services.Contracts;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Host
{
    /// <summary>Composes local-only SMTP secrets and the protected account-credential endpoint.</summary>
    internal static class AccountCredentialHosting
    {
        private const int MaximumCredentialMessageBytes = 8192;
        private const int MaximumCredentialStringCharacters = 1024;
        private const int MaximumConcurrentCredentialCalls = 8;
        private const int MaximumConcurrentCredentialSessions = 32;
        private const int MaximumCredentialServiceInstances = 1;
        private const string DefaultAppFolderName = "MisionesBazas";
        private const string DefaultServerFolderName = "Server";
        private const string DefaultConfigurationFolderName = "Configuration";
        private const string CredentialEndpointAddress = "net.tcp://localhost:8090/AccountCredentialService";
        private const string CredentialBindingName = "PlayerProfileBinding";
        private const string MetadataEndpointAddress = "mex";

        private static SmtpDeliveryOptions LoadMailOptions(string directory, ILoggerFactory loggerFactory)
        {
            SmtpDeliveryOptions options;
            try
            {
                options = SmtpDeliveryOptions.Load(directory);
            }
            catch (IOException)
            {
                options = MailConfigurationUnavailable(loggerFactory);
            }
            catch (UnauthorizedAccessException)
            {
                options = MailConfigurationUnavailable(loggerFactory);
            }
            catch (System.Xml.XmlException)
            {
                options = MailConfigurationUnavailable(loggerFactory);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                options = MailConfigurationUnavailable(loggerFactory);
            }
            catch (FormatException)
            {
                options = MailConfigurationUnavailable(loggerFactory);
            }

            return options;
        }

        private static SmtpDeliveryOptions MailConfigurationUnavailable(ILoggerFactory loggerFactory)
        {
            loggerFactory.CreateLogger<SmtpTransactionalEmailSender>().Warning(
                "Local SMTP configuration is unavailable; email workflows remain disabled.");
            return new SmtpDeliveryOptions();
        }

        internal static ServiceHost Create(IAccountAccessPolicy accessPolicy, ILoggerFactory loggerFactory)
        {
            return Create(accessPolicy, loggerFactory, GetDefaultConfigurationDirectory());
        }

        internal static ServiceHost Create(IAccountAccessPolicy accessPolicy, ILoggerFactory loggerFactory,
            string directory)
        {
            return Create(new AccountCredentialHostingContext
            {
                AccountAccess = accessPolicy,
                Challenges = new MemoryAccountCredentialChallengeStore()
            }, loggerFactory, directory);
        }

        internal static ServiceHost Create(AccountCredentialHostingContext context, ILoggerFactory loggerFactory)
        {
            return Create(context, loggerFactory, GetDefaultConfigurationDirectory());
        }

        private static string GetDefaultConfigurationDirectory()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                DefaultAppFolderName, DefaultServerFolderName, DefaultConfigurationFolderName);
        }

        private static ServiceHost Create(AccountCredentialHostingContext context, ILoggerFactory loggerFactory,
            string directory)
        {
            var sender = new SmtpTransactionalEmailSender(LoadMailOptions(directory, loggerFactory),
                loggerFactory.CreateLogger<SmtpTransactionalEmailSender>());
            ServiceHost host = null;
            bool isCreated = false;
            try
            {
                var dependencies = new AccountCredentialDependencyContext
                {
                    Challenges = context.Challenges,
                    Repository = new AccountCredentialRepository(
                        loggerFactory.CreateLogger<AccountCredentialRepository>()),
                    Cryptography = new AccountCredentialCryptography(directory),
                    AccountAccess = context.AccountAccess,
                    BlockedEmails = new BlockedAccountEmailRepository(
                        loggerFactory.CreateLogger<BlockedAccountEmailRepository>()),
                    SystemClock = new SystemClock(),
                    IdentifierGenerator = new GuidIdentifierGenerator()
                };
                var coordinator = new AccountCredentialUseCase(dependencies, sender);
                var implementation = new AccountCredentialService(coordinator,
                    loggerFactory.CreateLogger<AccountCredentialService>());
                host = new ServiceHost(implementation, new Uri(CredentialEndpointAddress));
                var binding = new NetTcpBinding(CredentialBindingName);
                binding.MaxReceivedMessageSize = MaximumCredentialMessageBytes;
                binding.ReaderQuotas.MaxStringContentLength = MaximumCredentialStringCharacters;
                host.AddServiceEndpoint(typeof(IAccountCredentialService), binding, string.Empty);
                HostTlsCertificateConfigurator.Configure(host);
                host.Description.Behaviors.Add(new ServiceMetadataBehavior());
                host.AddServiceEndpoint(ServiceMetadataBehavior.MexContractName,
                    MetadataExchangeBindings.CreateMexTcpBinding(), MetadataEndpointAddress);
                host.Description.Behaviors.Add(new ServiceThrottlingBehavior
                {
                    MaxConcurrentCalls = MaximumConcurrentCredentialCalls,
                    MaxConcurrentSessions = MaximumConcurrentCredentialSessions,
                    MaxConcurrentInstances = MaximumCredentialServiceInstances
                });
                host.Closed += (_, _) => sender.Dispose();
                host.Faulted += (_, _) => sender.Dispose();
                isCreated = true;
            }
            finally
            {
                if (!isCreated)
                {
                    sender.Dispose();
                    host?.Abort();
                }
            }

            return host;
        }
    }
}
