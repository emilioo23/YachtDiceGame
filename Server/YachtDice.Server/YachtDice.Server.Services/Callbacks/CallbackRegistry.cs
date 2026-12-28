using System;
using System.Collections.Generic;

namespace YachtDice.Server.Services.Callbacks
{
    using LogicLogging = YachtDice.Server.Logic.Logging;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Keeps the callback channel of each player subscribed to a room and notifies them. The events of the
    /// channels run outside the calls that WCF serializes, so every access to the dictionaries takes the lock.
    /// The lock is released before any client is notified, because a slow client must not stop the others.
    /// A concurrent dictionary is not enough because the data has two levels and an empty room is deleted.
    /// </summary>
    /// <typeparam name="TCallback">Callback contract the clients implement.</typeparam>
    internal class CallbackRegistry<TCallback> where TCallback : class
    {
        private readonly object _syncRoot = new object();

        private readonly Dictionary<string, Dictionary<string, TCallback>> _callbacksByRoom =
            new Dictionary<string, Dictionary<string, TCallback>>(StringComparer.OrdinalIgnoreCase);

        private readonly CallbackDelivery<TCallback> _delivery;

        /// <summary>
        /// Initializes an empty registry.
        /// </summary>
        /// <param name="channelState">Tells whether the channel of a player is open.</param>
        /// <exception cref="ArgumentNullException">What tells the state of the channels is null.</exception>
        public CallbackRegistry(IChannelState<TCallback> channelState)
        {
            var logger = new LogicLogging.AppLogger(typeof(CallbackRegistry<>));

            _delivery = new CallbackDelivery<TCallback>(channelState, logger);
        }

        /// <summary>
        /// Subscribes the callback channel of a player to a room. If the player was already subscribed, the
        /// new channel replaces the old one.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Callback channel of the player.</param>
        public void Register(LogicRooms.RoomMember member, TCallback callback)
        {
            lock (_syncRoot)
            {
                if (!_callbacksByRoom.TryGetValue(member.RoomCode, out Dictionary<string, TCallback> callbacks))
                {
                    callbacks = new Dictionary<string, TCallback>(StringComparer.Ordinal);
                    _callbacksByRoom[member.RoomCode] = callbacks;
                }

                callbacks[member.PlayerId] = callback;
            }
        }

        /// <summary>
        /// Unsubscribes a player from a room, whatever channel the player used.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        public void Remove(LogicRooms.RoomMember member)
        {
            lock (_syncRoot)
            {
                DeleteCallback(member);
            }
        }

        /// <summary>
        /// Unsubscribes a player only if the channel that is registered is the given one. It avoids that a
        /// channel that is already closed removes the new channel of the same player.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Callback channel that should be the registered one.</param>
        /// <returns>True if the player was unsubscribed.</returns>
        public bool RemoveIfCurrent(LogicRooms.RoomMember member, TCallback callback)
        {
            var isRemoved = false;

            lock (_syncRoot)
            {
                if (TryGetCallback(member, out TCallback currentCallback) && ReferenceEquals(currentCallback, callback))
                {
                    DeleteCallback(member);
                    isRemoved = true;
                }
            }

            return isRemoved;
        }

        /// <summary>
        /// Sends a notification to every player subscribed to the room. The players that cannot be reached are
        /// unsubscribed.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="sendNotification">Call to make on each callback channel.</param>
        public void Notify(string roomCode, Action<TCallback> sendNotification)
        {
            foreach (KeyValuePair<string, TCallback> recipient in CopyRecipients(roomCode))
            {
                if (!_delivery.TryDeliver(recipient.Value, sendNotification))
                {
                    RemoveIfCurrent(new LogicRooms.RoomMember(roomCode, recipient.Key), recipient.Value);
                }
            }
        }

        /// <summary>
        /// Sends a notification only to one player subscribed to the room. If the player cannot be reached, it
        /// is unsubscribed.
        /// </summary>
        /// <param name="member">Room and identifier of the player to notify.</param>
        /// <param name="sendNotification">Call to make on the callback channel.</param>
        public void NotifyPlayer(LogicRooms.RoomMember member, Action<TCallback> sendNotification)
        {
            TCallback callback = null;
            var isSubscribed = false;

            lock (_syncRoot)
            {
                isSubscribed = TryGetCallback(member, out callback);
            }

            if (isSubscribed && !_delivery.TryDeliver(callback, sendNotification))
            {
                RemoveIfCurrent(member, callback);
            }
        }

        private List<KeyValuePair<string, TCallback>> CopyRecipients(string roomCode)
        {
            var recipients = new List<KeyValuePair<string, TCallback>>();

            lock (_syncRoot)
            {
                if (_callbacksByRoom.TryGetValue(roomCode, out Dictionary<string, TCallback> callbacks))
                {
                    recipients.AddRange(callbacks);
                }
            }

            return recipients;
        }

        private bool TryGetCallback(LogicRooms.RoomMember member, out TCallback callback)
        {
            callback = null;

            return _callbacksByRoom.TryGetValue(member.RoomCode, out Dictionary<string, TCallback> callbacks)
                && callbacks.TryGetValue(member.PlayerId, out callback);
        }

        private void DeleteCallback(LogicRooms.RoomMember member)
        {
            if (_callbacksByRoom.TryGetValue(member.RoomCode, out Dictionary<string, TCallback> callbacks))
            {
                callbacks.Remove(member.PlayerId);

                if (callbacks.Count == 0)
                {
                    _callbacksByRoom.Remove(member.RoomCode);
                }
            }
        }
    }
}
