using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Repositories;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Keeps the games in progress in memory so the tests do not need the database.
    /// </summary>
    internal sealed class InMemoryGameCheckpointRepository : IGameCheckpointRepository
    {
        private const string FailureMessage = "The database is down.";

        private readonly Dictionary<string, GameCheckpointRecord> _checkpoints =
            new Dictionary<string, GameCheckpointRecord>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets whether saving a game fails, like a database that is down.
        /// </summary>
        public bool IsBroken { get; set; }

        /// <summary>
        /// Gets how many times a game was saved.
        /// </summary>
        public int SaveCount { get; private set; }

        /// <summary>
        /// Gets the saved game of a room.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <returns>The saved game, or null if the room has none.</returns>
        public GameCheckpointRecord Find(string roomCode)
        {
            _checkpoints.TryGetValue(roomCode, out GameCheckpointRecord checkpoint);

            return checkpoint;
        }

        /// <summary>
        /// Saves the current state of a game in progress, or creates it the first time.
        /// </summary>
        /// <param name="checkpoint">State of the game.</param>
        /// <exception cref="DataAccessException">The repository is broken.</exception>
        public void Save(GameCheckpointRecord checkpoint)
        {
            if (IsBroken)
            {
                throw new DataAccessException(FailureMessage);
            }

            _checkpoints[checkpoint.RoomCode] = checkpoint;
            SaveCount++;
        }

        /// <summary>
        /// Gets every game in progress that was saved.
        /// </summary>
        /// <returns>The games, or an empty list if there is none.</returns>
        public List<GameCheckpointRecord> FindAllCheckpoints()
        {
            return _checkpoints.Values.ToList();
        }

        /// <summary>
        /// Removes the saved game of a room.
        /// </summary>
        /// <param name="roomCode">Code of the room of the game.</param>
        /// <exception cref="DataAccessException">The repository is broken.</exception>
        public void Remove(string roomCode)
        {
            if (IsBroken)
            {
                throw new DataAccessException(FailureMessage);
            }

            _checkpoints.Remove(roomCode);
        }
    }
}
