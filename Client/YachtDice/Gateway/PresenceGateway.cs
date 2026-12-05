using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using YachtDice.Callbacks;
using YachtDice.Client.Logic.Logging;
using YachtDice.PresenceServiceReference;
using YachtDice.Utils;

namespace YachtDice.Gateway
{
    /// <summary>
    /// Keeps the player connected to the presence service while the game is open, knows which players are
    /// online and passes on the invitations to a room. The session of the player holds one instance that all
    /// the windows share. The changes arrive in
    /// a network thread while the windows read them in the thread of the interface. The connection, the name
    /// and the list of players change together, so they need the lock.
    /// </summary>
    public class PresenceGateway : IConnectionLossSource
    {
        private readonly object _syncRoot = new object();
        private readonly HashSet<string> _onlinePlayers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly AppLogger _logger;
        private PresenceServiceClient _client;
        private string _displayName;

        /// <summary>
        /// Initializes the gateway without a connection.
        /// </summary>
        public PresenceGateway()
        {
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Event triggered when the list of online players changes. It can be raised from any thread.
        /// </summary>
        public event Action PlayersChanged;

        /// <summary>
        /// Event triggered when the connection with the server is lost without the player leaving. It can be
        /// raised from any thread.
        /// </summary>
        public event Action ConnectionLost;

        /// <summary>
        /// Event triggered when the same account logs in on another computer and the session of this one ends. It
        /// can be raised from any thread.
        /// </summary>
        public event Action SessionReplaced;

        /// <summary>
        /// Event triggered when a friend request arrives, is accepted or a friend is removed. It can be raised
        /// from any thread.
        /// </summary>
        public event Action FriendsChanged;

        /// <summary>
        /// Event triggered when a friend invites the player to join a room. It can be raised from any thread.
        /// </summary>
        public event Action<RoomInvitation> InvitationReceived;

        /// <summary>
        /// Gets the names of the players who are online right now.
        /// </summary>
        public List<string> OnlinePlayers
        {
            get
            {
                List<string> onlinePlayers;

                lock (_syncRoot)
                {
                    onlinePlayers = _onlinePlayers.ToList();
                }

                return onlinePlayers;
            }
        }

        /// <summary>
        /// Connects the player to the presence service, unless it is already connected.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="sessionToken">Token of the session of the player, so the server knows who connects.</param>
        /// <returns>A task that finishes when the player is online.</returns>
        /// <exception cref="GatewayException">The server could not be reached.</exception>
        public async Task ConnectAsync(string displayName, string sessionToken)
        {
            if (!IsConnectedAs(displayName))
            {
                await Task.Run(() => Disconnect());
                await OpenConnectionAsync(displayName, sessionToken);
            }
        }

        /// <summary>
        /// Tells the server that the player left and closes the connection.
        /// </summary>
        public void Disconnect()
        {
            PresenceServiceClient client;
            string displayName;

            lock (_syncRoot)
            {
                client = _client;
                displayName = _displayName;
                _client = null;
                _displayName = null;
                _onlinePlayers.Clear();
            }

            if (client != null)
            {
                CloseClient(client, displayName);
            }

            PlayersChanged?.Invoke();
        }

        private void CloseClient(PresenceServiceClient client, string displayName)
        {
            try
            {
                client.Disconnect(displayName);
                client.Close();
            }
            catch (CommunicationException ex)
            {
                client.Abort();
                _logger.Warning(ex, LogMessages.PresenceCloseFailedLogMessage);
            }
            catch (TimeoutException ex)
            {
                client.Abort();
                _logger.Warning(ex, LogMessages.PresenceCloseFailedLogMessage);
            }
        }

        private bool IsConnectedAs(string displayName)
        {
            bool isConnected;

            lock (_syncRoot)
            {
                isConnected = _client != null
                    && string.Equals(_displayName, displayName, StringComparison.OrdinalIgnoreCase);
            }

            return isConnected;
        }

        private async Task OpenConnectionAsync(string displayName, string sessionToken)
        {
            var handler = new PresenceCallbackHandler();
            handler.PresenceChanged += HandlePresenceChanged;
            handler.InvitationReceived += HandleInvitationReceived;

            var client = new PresenceServiceClient(new InstanceContext(handler));
            ServerAddress.Apply(client.Endpoint);

            try
            {
                string[] names = await Task.Run(() => client.Connect(sessionToken));

                client.InnerChannel.Faulted += (sender, e) => HandleConnectionLost(client);
                client.InnerChannel.Closed += (sender, e) => HandleConnectionLost(client);
                SaveConnection(client, displayName, names);
            }
            catch (EndpointNotFoundException ex)
            {
                client.Abort();
                _logger.Error(ex, LogMessages.PresenceUnavailableLogMessage);
                throw new GatewayException(
                    GatewayErrorCode.ServerUnavailable,
                    LogMessages.ServerUnavailableMessage,
                    ex);
            }
            catch (CommunicationException ex)
            {
                client.Abort();
                _logger.Error(ex, LogMessages.PresenceUnavailableLogMessage);
                throw new GatewayException(GatewayErrorCode.ConnectionLost, LogMessages.ConnectionLostMessage, ex);
            }
            catch (TimeoutException ex)
            {
                client.Abort();
                _logger.Error(ex, LogMessages.PresenceUnavailableLogMessage);
                throw new GatewayException(
                    GatewayErrorCode.ServerUnavailable,
                    LogMessages.ServerUnavailableMessage,
                    ex);
            }
        }

        private void SaveConnection(PresenceServiceClient client, string displayName, IEnumerable<string> names)
        {
            lock (_syncRoot)
            {
                _client = client;
                _displayName = displayName;
                _onlinePlayers.Clear();
                _onlinePlayers.UnionWith(names);
            }

            PlayersChanged?.Invoke();
        }

        private void HandlePresenceChanged(string displayName, PresenceEventType eventType)
        {
            if (eventType == PresenceEventType.PlayerConnected || eventType == PresenceEventType.PlayerDisconnected)
            {
                UpdateOnlinePlayers(displayName, eventType);
                PlayersChanged?.Invoke();
            }
            else if (eventType == PresenceEventType.SessionReplaced)
            {
                EndReplacedSession();
            }
            else
            {
                FriendsChanged?.Invoke();
            }
        }

        private void EndReplacedSession()
        {
            PresenceServiceClient client;

            lock (_syncRoot)
            {
                client = _client;
                _client = null;
                _displayName = null;
                _onlinePlayers.Clear();
            }

            if (client != null)
            {
                Task.Run(() => client.Abort());
            }

            PlayersChanged?.Invoke();
            SessionReplaced?.Invoke();
        }

        private void HandleInvitationReceived(RoomInvitation invitation)
        {
            InvitationReceived?.Invoke(invitation);
        }

        private void UpdateOnlinePlayers(string displayName, PresenceEventType eventType)
        {
            lock (_syncRoot)
            {
                if (eventType == PresenceEventType.PlayerConnected)
                {
                    _onlinePlayers.Add(displayName);
                }
                else
                {
                    _onlinePlayers.Remove(displayName);
                }
            }
        }

        private void HandleConnectionLost(PresenceServiceClient client)
        {
            bool isCurrentClient;

            lock (_syncRoot)
            {
                isCurrentClient = ReferenceEquals(_client, client);

                if (isCurrentClient)
                {
                    _client = null;
                    _displayName = null;
                    _onlinePlayers.Clear();
                }
            }

            client.Abort();

            if (isCurrentClient)
            {
                PlayersChanged?.Invoke();
                ConnectionLost?.Invoke();
            }
        }
    }
}
