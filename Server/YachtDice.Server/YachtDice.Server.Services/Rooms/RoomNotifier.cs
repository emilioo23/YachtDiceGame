using System;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Callbacks;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Keeps the channel of each player who is inside a room and tells the players when something changes in it.
    /// The services of the rooms share it.
    /// </summary>
    public class RoomNotifier
    {
        private readonly CallbackRegistry<Contracts.IRoomCallback> _callbacks;

        /// <summary>
        /// Initializes the notifier without players.
        /// </summary>
        /// <param name="channelState">Tells whether the channel of a player is still open.</param>
        /// <exception cref="ArgumentNullException">The parameter is null.</exception>
        public RoomNotifier(IChannelState<Contracts.IRoomCallback> channelState)
        {
            if (channelState == null)
            {
                throw new ArgumentNullException(nameof(channelState), LogMessages.RoomNotifierNullDependencyMessage);
            }

            _callbacks = new CallbackRegistry<Contracts.IRoomCallback>(channelState);
        }

        /// <summary>
        /// Saves the channel of a player who entered a room.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Channel of the player.</param>
        public void Register(LogicRooms.RoomMember member, Contracts.IRoomCallback callback)
        {
            _callbacks.Register(member, callback);
        }

        /// <summary>
        /// Forgets the channel of a player.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        public void Remove(LogicRooms.RoomMember member)
        {
            _callbacks.Remove(member);
        }

        /// <summary>
        /// Forgets the channel of a player only if the player has not entered again with another one.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Channel that ended.</param>
        /// <returns>True if the channel was the current one of the player.</returns>
        public bool RemoveIfCurrent(LogicRooms.RoomMember member, Contracts.IRoomCallback callback)
        {
            return _callbacks.RemoveIfCurrent(member, callback);
        }

        /// <summary>
        /// Sends the state of the room to every player who is inside.
        /// </summary>
        /// <param name="room">State of the room.</param>
        /// <param name="eventType">What happened in the room.</param>
        public void Broadcast(LogicRooms.RoomDetails room, Contracts.RoomEventType eventType)
        {
            Contracts.RoomState roomState = Mapping.RoomMapper.ToContract(room);

            _callbacks.Notify(room.Code, callback => callback.RoomChanged(roomState, eventType));
        }

        /// <summary>
        /// Sends the state of the room to a player who is no longer inside and forgets the channel.
        /// </summary>
        /// <param name="room">State of the room.</param>
        /// <param name="removedMember">Room and identifier of the player who is no longer inside.</param>
        /// <param name="eventType">Why the player is no longer inside.</param>
        public void TellRemovedPlayer(
            LogicRooms.RoomDetails room,
            LogicRooms.RoomMember removedMember,
            Contracts.RoomEventType eventType)
        {
            Contracts.RoomState roomState = Mapping.RoomMapper.ToContract(room);

            _callbacks.NotifyPlayer(removedMember, callback => callback.RoomChanged(roomState, eventType));
            _callbacks.Remove(removedMember);
        }
    }
}
