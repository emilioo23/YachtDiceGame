using System;
using System.ServiceModel;
using YachtDice.Client.Logic.Logging;
using YachtDice.Utils;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Writes in the log the failures of the connection with the server and creates the error that the windows
    /// understand. The gateways share it, so all of them treat the same failure in the same way.
    /// </summary>
    public sealed class ConnectionFailureHandler
    {
        private readonly AppLogger _logger;
        private readonly string _logMessage;

        /// <summary>
        /// Initializes the handler of a gateway.
        /// </summary>
        /// <param name="logger">Logger of the gateway that makes the calls.</param>
        /// <param name="logMessage">Line that is written in the log when a call fails.</param>
        /// <exception cref="ArgumentNullException">The logger or the line is null.</exception>
        public ConnectionFailureHandler(AppLogger logger, string logMessage)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger), LogMessages.NullLoggerMessage);
            _logMessage = logMessage
                ?? throw new ArgumentNullException(nameof(logMessage), LogMessages.NullLogLineMessage);
        }

        /// <summary>
        /// Handles a server that does not answer because nobody is listening in its address.
        /// </summary>
        /// <param name="exception">Failure of the call.</param>
        /// <returns>The error to throw, which says that the server is not available.</returns>
        public GatewayException CreateException(EndpointNotFoundException exception)
        {
            return CreateUnavailableException(exception);
        }

        /// <summary>
        /// Handles a connection that broke during a call.
        /// </summary>
        /// <param name="exception">Failure of the call.</param>
        /// <returns>The error to throw, which says that the connection was lost.</returns>
        public GatewayException CreateException(CommunicationException exception)
        {
            return CreateLoggedException(
                GatewayErrorCode.ConnectionLost,
                LogMessages.ConnectionLostMessage,
                exception);
        }

        /// <summary>
        /// Handles a server that did not answer while the connection was being opened.
        /// </summary>
        /// <param name="exception">Failure of the call.</param>
        /// <returns>The error to throw, which says that the server is not available.</returns>
        public GatewayException CreateException(TimeoutException exception)
        {
            return CreateUnavailableException(exception);
        }

        /// <summary>
        /// Handles a server that took too long to answer a request through a connection that is still open.
        /// </summary>
        /// <param name="exception">Failure of the call.</param>
        /// <returns>The error to throw, which says that the server is taking too long.</returns>
        public GatewayException CreateTimedOutException(TimeoutException exception)
        {
            return CreateLoggedException(
                GatewayErrorCode.ServerTimedOut,
                LogMessages.ServerTimedOutMessage,
                exception);
        }

        private GatewayException CreateUnavailableException(Exception exception)
        {
            return CreateLoggedException(
                GatewayErrorCode.ServerUnavailable,
                LogMessages.ServerUnavailableMessage,
                exception);
        }

        private GatewayException CreateLoggedException(
            GatewayErrorCode errorCode,
            string message,
            Exception exception)
        {
            _logger.Error(exception, _logMessage);

            return new GatewayException(errorCode, message, exception);
        }
    }
}
