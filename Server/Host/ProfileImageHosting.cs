using System;
using System.Configuration;
using System.IO;
using System.Net.Security;
using System.Security.Authentication;
using System.ServiceModel;
using System.ServiceModel.Description;
using Application.Models;
using Application.Ports;
using Application.UseCases;
using Host.Security;
using Infrastructure.Gameplay;
using Infrastructure.ProfileImages;
using Persistence.Repository;
using ProfileImages;
using Services.Contracts;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Host
{
    internal static class ProfileImageHosting
    {
        private const string ProfileImagesDirectorySettingKey = "ProfileImagesDirectory";
        private const string ProfileImageEndpointAddressSettingKey = "ProfileImageEndpointAddress";
        private const string DefaultAppFolderName = "MisionesBazas";
        private const string DefaultServerFolderName = "Server";
        private const string DefaultProfileImagesFolderName = "ProfileImages";
        private const string DefaultEndpointAddress = "net.tcp://localhost:8090/ProfileImageService";
        private const string MetadataEndpointAddress = "mex";
        private const int SendTimeoutSeconds = 5;
        private const int ReceiveTimeoutMinutes = 5;
        private const int MaximumConcurrentCalls = 8;
        private const int MaximumConcurrentSessions = 128;
        private const int MaximumConcurrentInstances = 1;

        internal static IProfileImageStorage CreateStorage(ILoggerFactory loggerFactory)
        {
            string storageDirectory = ConfigurationManager.AppSettings[ProfileImagesDirectorySettingKey];
            if (string.IsNullOrWhiteSpace(storageDirectory))
            {
                storageDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    DefaultAppFolderName, DefaultServerFolderName, DefaultProfileImagesFolderName);
            }
            return new FileProfileImageStorage(storageDirectory,
                loggerFactory.CreateLogger<FileProfileImageStorage>());
        }

        internal static ServiceHost Create(ProfileImageHostingContext context, ILoggerFactory loggerFactory)
        {
            var playerProfileRepository = new PlayerProfileRepository(
                loggerFactory.CreateLogger<PlayerProfileRepository>(), context.DatabaseRecoveryMonitor);
            var useCase = new ProfileImageUseCase(
                new ProfileImageDependencyContext
                {
                    ProfileImageProcessor = new ProfileImageProcessor(),
                    ProfileImageStorage = CreateStorage(loggerFactory),
                    PlayerProfileRepository = playerProfileRepository,
                    ActiveProfileImageLookup = playerProfileRepository,
                    IdentifierGenerator = new GuidIdentifierGenerator(),
                    LastKnownAccountData = context.LastKnownAccountData
                },
                loggerFactory.CreateLogger<ProfileImageUseCase>());
            var service = new ProfileImageService(new ProfileImageServiceDependencyContext
            {
                ProfileImageUseCase = useCase,
                AccountAccessPolicy = context.AccountAccessPolicy,
                SubscriptionHub = new ProfileImageSubscriptionHub(
                    loggerFactory.CreateLogger<ProfileImageSubscriptionHub>())
            }, loggerFactory.CreateLogger<ProfileImageService>());
            string endpointAddress = ConfigurationManager.AppSettings[ProfileImageEndpointAddressSettingKey] ??
                DefaultEndpointAddress;
            var host = new ServiceHost(service, new Uri(endpointAddress));
            NetTcpBinding binding = CreateBinding();
            host.AddServiceEndpoint(typeof(IProfileImageService), binding, string.Empty);
            HostTlsCertificateConfigurator.Configure(host);
            if (host.Description.Behaviors.Find<ServiceMetadataBehavior>() == null)
            {
                host.Description.Behaviors.Add(new ServiceMetadataBehavior { HttpGetEnabled = false });
            }
            host.AddServiceEndpoint(ServiceMetadataBehavior.MexContractName,
                MetadataExchangeBindings.CreateMexTcpBinding(), MetadataEndpointAddress);
            host.Description.Behaviors.Add(new ServiceThrottlingBehavior
            {
                MaxConcurrentCalls = MaximumConcurrentCalls,
                MaxConcurrentSessions = MaximumConcurrentSessions,
                MaxConcurrentInstances = MaximumConcurrentInstances
            });
            return host;
        }

        internal static NetTcpBinding CreateBinding()
        {
            var binding = new NetTcpBinding(SecurityMode.Transport)
            {
                MaxReceivedMessageSize = ProfileImageLimitPolicy.MaximumTransportMessageBytes,
                MaxBufferSize = ProfileImageLimitPolicy.MaximumTransportMessageBytes,
                SendTimeout = TimeSpan.FromSeconds(SendTimeoutSeconds),
                ReceiveTimeout = TimeSpan.FromMinutes(ReceiveTimeoutMinutes)
            };
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Certificate;
            binding.Security.Transport.ProtectionLevel = ProtectionLevel.EncryptAndSign;
            binding.Security.Transport.SslProtocols = SslProtocols.Tls12;
            binding.ReaderQuotas.MaxArrayLength = ProfileImageLimitPolicy.MaximumUploadBytes;
            return binding;
        }
    }
}
