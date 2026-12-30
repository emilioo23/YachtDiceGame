using System;
using System.ServiceModel;
using System.Threading.Tasks;
using YachtDice.Client.Logic.Logging;
using YachtDice.Utils;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Common behavior of the gateways: it runs each call to the server without blocking the interface
    /// and converts the failures into <see cref="GatewayException"/>.
    /// </summary>
    /// <typeparam name="TClient">Type of the generated WCF client that the gateway uses.</typeparam>
    /// <typeparam name="TChannel">Service contract of the generated WCF client.</typeparam>
    public abstract class GatewayBase<TClient, TChannel>
        where TClient : ClientBase<TChannel>, new()
        where TChannel : class
    {
        private readonly AppLogger _logger;
        private readonly ConnectionFailureHandler _connectionFailures;

        /// <summary>
        /// Initializes the logger with the type of the gateway that inherits from this class.
        /// </summary>
        protected GatewayBase()
        {
            _logger = new AppLogger(GetType());
            _connectionFailures = new ConnectionFailureHandler(_logger, LogMessages.ServerUnavailableLogMessage);
        }

        /// <summary>
        /// Runs a call to the server in the background and closes the client when it finishes.
        /// </summary>
        /// <typeparam name="TResult">Type of the answer of the call.</typeparam>
        /// <param name="operation">Call to make with the WCF client.</param>
        /// <returns>The answer of the server.</returns>
        /// <exception cref="GatewayException">The server reported an error or could not be reached.</exception>
        protected async Task<TResult> ExecuteAsync<TResult>(Func<TClient, TResult> operation)
        {
            TClient client = CreateConfiguredClient();
            TResult operationResult;

            try
            {
                operationResult = await Task.Run(() => operation(client));
                client.Close();
            }
            catch (FaultException ex)
            {
                _logger.Error(ex, LogMessages.ServerFaultLogMessage);
                throw new GatewayException(GatewayErrorCodeParser.Parse(ex), LogMessages.ServerFaultMessage, ex);
            }
            catch (EndpointNotFoundException ex)
            {
                throw _connectionFailures.CreateException(ex);
            }
            catch (CommunicationException ex)
            {
                throw _connectionFailures.CreateException(ex);
            }
            catch (TimeoutException ex)
            {
                throw _connectionFailures.CreateException(ex);
            }
            finally
            {
                if (client.State != CommunicationState.Closed)
                {
                    client.Abort();
                }
            }

            return operationResult;
        }

        private static TClient CreateConfiguredClient()
        {
            var client = new TClient();

            ServerAddress.Apply(client.Endpoint);

            return client;
        }
    }
}
