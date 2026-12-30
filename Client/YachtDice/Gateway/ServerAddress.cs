using System;
using System.Configuration;
using System.ServiceModel;
using System.ServiceModel.Description;
using YachtDice.Client.Logic.Logging;
using YachtDice.Utils;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Points the endpoints of the generated WCF clients to the server configured in the application settings.
    /// </summary>
    internal static class ServerAddress
    {
        private const string ServerIpKey = "ServerIp";

        private static readonly AppLogger _logger = new AppLogger(typeof(ServerAddress));

        /// <summary>
        /// Replaces the host of the endpoint with the server address of the application settings. When the
        /// setting is missing, the endpoint keeps the address written in its configuration, the one that the
        /// installer fills in.
        /// </summary>
        /// <param name="endpoint">Endpoint of a generated WCF client.</param>
        /// <exception cref="GatewayException">The address of the settings is not valid, so the server cannot
        /// be reached.</exception>
        public static void Apply(ServiceEndpoint endpoint)
        {
            string serverIp = ConfigurationManager.AppSettings[ServerIpKey];

            if (!string.IsNullOrWhiteSpace(serverIp))
            {
                endpoint.Address = new EndpointAddress(
                    BuildUri(endpoint.Address.Uri, serverIp),
                    endpoint.Address.Identity,
                    endpoint.Address.Headers);
            }
        }

        private static Uri BuildUri(Uri currentUri, string serverIp)
        {
            var builder = new UriBuilder(currentUri) { Host = serverIp };
            Uri serverUri;

            try
            {
                serverUri = builder.Uri;
            }
            catch (UriFormatException ex)
            {
                _logger.Error(ex, LogMessages.InvalidServerAddressMessage);
                throw new GatewayException(
                    GatewayErrorCode.ServerUnavailable,
                    LogMessages.InvalidServerAddressMessage,
                    ex);
            }

            return serverUri;
        }
    }
}
