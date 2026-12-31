using System.Collections.Generic;
using YachtDice.Server.Contracts.Rooms;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Client of the tests that remembers what the server told it about its room.
    /// </summary>
    internal sealed class FakeRoomCallback : IRoomCallback
    {
        /// <summary>
        /// Gets the events that the client received, from the oldest to the newest.
        /// </summary>
        public List<RoomEventType> ReceivedEvents { get; } = new List<RoomEventType>();

        /// <summary>
        /// Gets or sets a value indicating whether the client is still connected.
        /// </summary>
        public bool IsOpen { get; set; } = true;

        /// <summary>
        /// Remembers the event that the server sent about the room.
        /// </summary>
        /// <param name="room">State of the room after the change.</param>
        /// <param name="eventType">What happened in the room.</param>
        public void RoomChanged(RoomState room, RoomEventType eventType)
        {
            ReceivedEvents.Add(eventType);
        }
    }
}
