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

        /// <inheritdoc />
        public void RoomChanged(RoomState room, RoomEventType eventType)
        {
            ReceivedEvents.Add(eventType);
        }
    }
}
