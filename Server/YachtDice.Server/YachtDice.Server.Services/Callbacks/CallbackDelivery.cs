using System;
using System.ServiceModel;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services.Callbacks
{
    using LogicLogging = YachtDice.Server.Logic.Logging;

    /// <summary>
    /// Delivers one notification to a client callback channel. The room registry and the presence service use it,
    /// so the rule of what counts as a lost client lives in one place.
    /// </summary>
    /// <typeparam name="TCallback">Callback contract that the clients implement.</typeparam>
    internal sealed class CallbackDelivery<TCallback>
        where TCallback : class
    {
        private readonly IChannelState<TCallback> _channelState;
        private readonly LogicLogging.AppLogger _logger;

        /// <summary>
        /// Initializes the delivery of one kind of notification.
        /// </summary>
        /// <param name="channelState">Tells whether the channel of a client is open.</param>
        /// <param name="logger">Logger of the class that sends the notifications.</param>
        /// <exception cref="ArgumentNullException">One of the two dependencies is null.</exception>
        public CallbackDelivery(IChannelState<TCallback> channelState, LogicLogging.AppLogger logger)
        {
            _channelState = channelState
                ?? throw new ArgumentNullException(nameof(channelState), LogMessages.NullChannelStateMessage);
            _logger = logger ?? throw new ArgumentNullException(nameof(logger), LogMessages.NullLoggerMessage);
        }

        /// <summary>
        /// Makes the call on the channel if it is open. A channel that is closed, broken or too slow counts as a
        /// client that cannot be reached; any other error is a bug and is not caught.
        /// </summary>
        /// <param name="callback">Callback channel of the client.</param>
        /// <param name="sendNotification">Call to make on the channel.</param>
        /// <returns>True if the notification reached the client.</returns>
        public bool TryDeliver(TCallback callback, Action<TCallback> sendNotification)
        {
            var isDelivered = false;

            if (_channelState.IsChannelOpen(callback))
            {
                try
                {
                    sendNotification(callback);
                    isDelivered = true;
                }
                catch (CommunicationException ex)
                {
                    _logger.Warning(ex, LogMessages.DeliveryFailedMessage);
                }
                catch (TimeoutException ex)
                {
                    _logger.Warning(ex, LogMessages.DeliveryFailedMessage);
                }
            }

            return isDelivered;
        }
    }
}
