using System;
using System.Globalization;

namespace Model.Services
{
    /// <summary>
    /// Centralizes the server IP address, fixed port, and WCF service URIs for all client proxies.
    /// </summary>
    public static class ServerEndpointConfig
    {
        /// <summary>
        /// Target server IP address or host name used by all client WCF endpoints.
        /// </summary>
        public const string ServerIp = "192.168.100.10";

        /// <summary>
        /// Fixed TCP port exposed by the server host.
        /// </summary>
        public const int ServerPort = 8090;

        public const string UserLoginServicePath = "UserLoginService";
        public const string LobbyServicePath = "LobbyService";
        public const string AccountManagementServicePath = "AccountManagementService";
        public const string FriendshipServicePath = "FriendshipService";
        public const string FriendsRequestServicePath = "FriendsRequestService";
        public const string PlayerProfileServicePath = "PlayerProfileService";
        public const string AccountCredentialServicePath = "AccountCredentialService";
        public const string ProfileImageServicePath = "ProfileImageService";

        private const char PathSeparatorChar = '/';
        private const string Ipv6HostPrefix = "[";
        private const string Ipv6HostFormat = "[{0}]";
        private const string NetTcpUriFormat = "net.tcp://{0}:{1}/{2}";
        private const string EmptyServicePathMessage = "Service path cannot be empty.";

        /// <summary>
        /// Builds the Net.TCP <see cref="Uri"/> for the specified relative service path.
        /// </summary>
        /// <param name="servicePath">Relative WCF service path.</param>
        /// <returns>The full Net.TCP service <see cref="Uri"/>.</returns>
        public static Uri BuildServiceUri(string servicePath)
        {
            if (string.IsNullOrWhiteSpace(servicePath))
            {
                throw new ArgumentException(EmptyServicePathMessage, nameof(servicePath));
            }

            string normalizedPath = servicePath.Trim().TrimStart(PathSeparatorChar);
            string formattedHost = FormatHostForUri(ServerIp.Trim());
            string uriText = string.Format(CultureInfo.InvariantCulture, NetTcpUriFormat, formattedHost, ServerPort,
                normalizedPath);
            return new Uri(uriText);
        }

        /// <summary>
        /// Builds the Net.TCP endpoint address string for the specified relative service path.
        /// </summary>
        /// <param name="servicePath">Relative WCF service path.</param>
        /// <returns>The absolute Net.TCP endpoint address string.</returns>
        public static string BuildServiceAddress(string servicePath)
        {
            return BuildServiceUri(servicePath).AbsoluteUri;
        }

        private static string FormatHostForUri(string host)
        {
            string formattedHost = host;
            if (Uri.CheckHostName(host) == UriHostNameType.IPv6 &&
                !host.StartsWith(Ipv6HostPrefix, StringComparison.Ordinal))
            {
                formattedHost = string.Format(CultureInfo.InvariantCulture, Ipv6HostFormat, host);
            }

            return formattedHost;
        }
    }
}
