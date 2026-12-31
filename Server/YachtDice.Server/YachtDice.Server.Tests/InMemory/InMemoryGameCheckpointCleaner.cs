using YachtDice.Server.Logic.Game;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Remembers the room whose saved game was removed.
    /// </summary>
    internal sealed class InMemoryGameCheckpointCleaner : IGameCheckpointCleaner
    {
        /// <summary>
        /// Gets the code of the last room whose saved game was removed, or null if none was.
        /// </summary>
        public string CleanedRoomCode { get; private set; }

        /// <summary>
        /// Remembers the room whose saved game has to be removed.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void RemoveIfForgotten(string roomCode)
        {
            CleanedRoomCode = roomCode;
        }
    }
}
