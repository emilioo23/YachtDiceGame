using System;
using System.Collections.Concurrent;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Saves the progress of the games for a restart of the server. If the database fails the game goes on, and
    /// it tells once for each game that the players have to be warned.
    /// </summary>
    internal sealed class GameProgressSaver
    {
        private readonly IGameCheckpointService _checkpoints;
        private readonly ConcurrentDictionary<string, bool> _warnedByFailedRoom =
            new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly AppLogger _logger;

        /// <summary>
        /// Initializes a saver without failures.
        /// </summary>
        /// <param name="checkpoints">Saves the games in progress.</param>
        public GameProgressSaver(IGameCheckpointService checkpoints)
        {
            _checkpoints = checkpoints
                ?? throw new ArgumentNullException(nameof(checkpoints),
                    LogMessages.GameProgressSaverNullDependencyMessage);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Starts saving the game of a room, if every player has an account.
        /// </summary>
        /// <param name="room">Room whose game just started.</param>
        /// <param name="snapshot">State of the game.</param>
        public void Start(RoomDetails room, GameSnapshot snapshot)
        {
            _warnedByFailedRoom.TryRemove(room.Code, out _);

            try
            {
                if (_checkpoints.Track(room))
                {
                    _checkpoints.Save(room.Code, snapshot);
                }
            }
            catch (DataAccessException ex)
            {
                HandleFailure(room.Code, ex);
            }
        }

        /// <summary>
        /// Saves the current state of a game.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="snapshot">State of the game.</param>
        /// <returns>True if the progress could not be saved and the players have not been warned yet.</returns>
        public bool Save(string roomCode, GameSnapshot snapshot)
        {
            try
            {
                _checkpoints.Save(roomCode, snapshot);
            }
            catch (DataAccessException ex)
            {
                HandleFailure(roomCode, ex);
            }

            return _warnedByFailedRoom.TryUpdate(roomCode, true, false);
        }

        /// <summary>
        /// Stops saving the game of a room because it ended.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void Forget(string roomCode)
        {
            _warnedByFailedRoom.TryRemove(roomCode, out _);

            try
            {
                _checkpoints.Forget(roomCode);
            }
            catch (DataAccessException ex)
            {
                _logger.Error(ex, LogMessages.CheckpointNotRemovedLogMessage);
            }
        }

        private void HandleFailure(string roomCode, DataAccessException exception)
        {
            _logger.Error(exception, LogMessages.CheckpointNotSavedLogMessage);
            _warnedByFailedRoom.TryAdd(roomCode, false);
        }
    }
}
