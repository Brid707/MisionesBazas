using System;
using System.Configuration;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
using System.ServiceModel.Security;
using System.Threading.Tasks;
using Model.ProfileImageService;
using Model.Security;
using ProfileImages;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>
    /// Adapts the profile image contract to an authenticated WCF channel.
    /// </summary>
    [CallbackBehavior(UseSynchronizationContext = false, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class ProfileImageClient : IProfileImageClient, IProfileImageServiceCallback
    {
        private const int CloseTimeoutSeconds = 2;
        private const int OpenTimeoutSeconds = 5;
        private const int SendTimeoutSeconds = 10;
        private const string ServerCertificateDnsSettingKey = "ServerTlsCertificateDnsName";
        private const string ClientCertificateSubjectSettingKey = "ClientTlsCertificateSubject";
        private const string DefaultServerCertificateDnsName = "TrickTakingMissionsServer";
        private const string DefaultClientCertificateSubject = "TrickTakingMissionsClient";
        private const string ConnectionFailedLogTemplate = "Profile image connection failed: {ExceptionType}.";
        private const string ConnectionTimedOutLogTemplate = "Profile image connection timed out: {ExceptionType}.";

        private readonly string _endpointAddress;
        private readonly ILoggerService _logger;
        private DuplexChannelFactory<IProfileImageService> _channelFactory;
        private IProfileImageService _profileImageChannel;

        public ProfileImageClient(string endpointAddress, ILoggerService logger)
        {
            _endpointAddress = endpointAddress;
            _logger = logger;
        }

        public event EventHandler<ProfileImageChangedEventArgs> ProfileImageChanged;

        public Task<PlayerProfileImageReference[]> GetPlayerProfileImagesAsync(int[] profileOwnerUserIds)
        {
            return ExecuteAsync(channel => channel.GetPlayerProfileImages(profileOwnerUserIds));
        }

        public Task<ProfileImageContent> GetProfileImageAsync(Guid profileImageId)
        {
            return ExecuteAsync(channel => channel.GetProfileImage(profileImageId));
        }

        public Task<PlayerProfileImageReference> ChangeOwnProfileImageAsync(byte[] selectedProfileImageBytes)
        {
            return ExecuteAsync(channel => channel.ChangeOwnProfileImage(new ProfileImageUpload
            {
                SelectedProfileImageBytes = selectedProfileImageBytes
            }));
        }

        public Task SubscribeProfileImageChangesAsync(int[] profileOwnerUserIds)
        {
            return ExecuteAsync(channel => IsImageSubscriptionRegistered(channel, profileOwnerUserIds));
        }

        private static bool IsImageSubscriptionRegistered(IProfileImageService channel, int[] profileOwnerUserIds)
        {
            channel.SubscribeProfileImageChanges(profileOwnerUserIds);
            return true;
        }

        public void OnPlayerProfileImageChanged(int profileOwnerUserId)
        {
            ProfileImageChanged?.Invoke(this, new ProfileImageChangedEventArgs(profileOwnerUserId));
        }

        private Task<T> ExecuteAsync<T>(Func<IProfileImageService, T> operation)
        {
            return Task.Run(() => ExecuteOperation(operation));
        }

        private T ExecuteOperation<T>(Func<IProfileImageService, T> operation)
        {
            T result;
            try
            {
                EnsureChannel();
                result = operation(_profileImageChannel);
            }
            catch (FaultException<ProfileImageFault> ex)
            {
                throw new ProfileImageOperationException(ex.Detail.FailureCode, ex);
            }
            catch (CommunicationException ex)
            {
                _logger.Warning(ConnectionFailedLogTemplate, ex.GetType().Name);
                Dispose();
                throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.ImageConnectionUnavailable, ex);
            }
            catch (TimeoutException ex)
            {
                _logger.Warning(ConnectionTimedOutLogTemplate, ex.GetType().Name);
                Dispose();
                throw new ProfileImageOperationException(ProfileImageFailureCodeCatalog.ImageConnectionUnavailable, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                throw TranslateSetupFailure(ex);
            }
            catch (UriFormatException ex)
            {
                throw TranslateSetupFailure(ex);
            }
            catch (ArgumentException ex)
            {
                throw TranslateSetupFailure(ex);
            }
            catch (InvalidOperationException ex)
            {
                throw TranslateSetupFailure(ex);
            }
            catch (CryptographicException ex)
            {
                throw TranslateSetupFailure(ex);
            }
            return result;
        }

        private ProfileImageOperationException TranslateSetupFailure(Exception failure)
        {
            _logger.Warning("Profile image channel setup failed with {ExceptionType}.", failure.GetType().Name);
            Dispose();
            return new ProfileImageOperationException(ProfileImageFailureCodeCatalog.ImageConnectionUnavailable,
                failure);
        }

        private void EnsureChannel()
        {
            if (_profileImageChannel == null || ((ICommunicationObject)_profileImageChannel).State !=
                CommunicationState.Opened)
            {
                Dispose();
                NetTcpBinding binding = CreateBinding();
                string serverDnsName = ReadSettingOrDefault(
                    ServerCertificateDnsSettingKey, DefaultServerCertificateDnsName);
                string clientSubject = ReadSettingOrDefault(
                    ClientCertificateSubjectSettingKey, DefaultClientCertificateSubject);
                var endpointAddress = new EndpointAddress(
                    new Uri(_endpointAddress), EndpointIdentity.CreateDnsIdentity(serverDnsName));
                _channelFactory = new DuplexChannelFactory<IProfileImageService>(new InstanceContext(this),
                    binding, endpointAddress);
                _channelFactory.Credentials.ClientCertificate.SetCertificate(
                    StoreLocation.CurrentUser, StoreName.My, X509FindType.FindBySubjectName, clientSubject);
                _channelFactory.Credentials.ServiceCertificate.Authentication.CertificateValidationMode =
                    X509CertificateValidationMode.ChainTrust;
                _channelFactory.Credentials.ServiceCertificate.Authentication.RevocationMode =
                    X509RevocationMode.NoCheck;
                _channelFactory.Credentials.ServiceCertificate.Authentication.TrustedStoreLocation =
                    StoreLocation.CurrentUser;
                _channelFactory.Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
                _profileImageChannel = _channelFactory.CreateChannel();
                ((ICommunicationObject)_profileImageChannel).Open();
            }
        }

        internal static NetTcpBinding CreateBinding()
        {
            var binding = new NetTcpBinding(SecurityMode.Transport)
            {
                MaxReceivedMessageSize = ProfileImageLimitPolicy.MaximumTransportMessageBytes,
                MaxBufferSize = ProfileImageLimitPolicy.MaximumTransportMessageBytes,
                CloseTimeout = TimeSpan.FromSeconds(CloseTimeoutSeconds),
                OpenTimeout = TimeSpan.FromSeconds(OpenTimeoutSeconds),
                SendTimeout = TimeSpan.FromSeconds(SendTimeoutSeconds)
            };
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Certificate;
            binding.Security.Transport.ProtectionLevel = ProtectionLevel.EncryptAndSign;
            binding.Security.Transport.SslProtocols = SslProtocols.Tls12;
            binding.ReaderQuotas.MaxArrayLength = ProfileImageLimitPolicy.MaximumUploadBytes;
            return binding;
        }

        private static string ReadSettingOrDefault(string settingKey, string defaultValue)
        {
            string configured = ConfigurationManager.AppSettings[settingKey];
            return string.IsNullOrWhiteSpace(configured) ? defaultValue : configured;
        }

        public void Dispose()
        {
            GameChannelCloser.CloseChannel(_profileImageChannel as ICommunicationObject, _logger);
            GameChannelCloser.CloseChannel(_channelFactory, _logger);
            _profileImageChannel = null;
            _channelFactory = null;
        }
    }
}
