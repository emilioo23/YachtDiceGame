using System;
using System.Collections.Concurrent;
using YachtDice.Server.Data.Logging;

namespace YachtDice.Server.Services
{
    using DataExceptions = YachtDice.Server.Data.Exceptions;
    using LogicGame = YachtDice.Server.Logic.Game;
    using LogicLogging = YachtDice.Server.Logic.Logging;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Saves the progress of the games for a restart of the server. If the database fails the game goes on, and
    /// it tells once for each game that the players have to be warned.
    /// </summary>
    internal sealed class GameProgressSaver
    {
        private readonly LogicGame.IGameCheckpointService _checkpoints;
        private readonly ConcurrentDictionary<string, bool> _warnedByFailedRoom =
            new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly LogicLogging.AppLogger _logger;

        /// <summary>
        /// Initializes a saver without failures.
        /// </summary>
        /// <param name="checkpoints">Saves the games in progress.</param>
        public GameProgressSaver(LogicGame.IGameCheckpointService checkpoints)
        {
            _checkpoints = checkpoints
                ?? throw new ArgumentNullException(nameof(checkpoints),
                    LogMessages.GameProgressSaverNullDependencyMessage);
            _logger = new LogicLogging.AppLogger(GetType());
        }

        /// <summary>
        /// Starts saving the game of a room, if every player has an account.
        /// </summary>
        /// <param name="room">Room whose game just started.</param>
        /// <param name="snapshot">State of the game.</param>
        public void Start(LogicRooms.RoomDetails room, LogicGame.GameSnapshot snapshot)
        {
            _warnedByFailedRoom.TryRemove(room.Code, out _);

            try
            {
                if (_checkpoints.Track(room))
                {
                    _checkpoints.Save(room.Code, snapshot);
                }
            }
            catch (DataExceptions.DataAccessException ex)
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
        public bool Save(string roomCode, LogicGame.GameSnapshot snapshot)
        {
            try
            {
                _checkpoints.Save(roomCode, snapshot);
            }
            catch (DataExceptions.DataAccessException ex)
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
            catch (DataExceptions.DataAccessException ex)
            {
                _logger.Error(ex, LogMessages.CheckpointNotRemovedLogMessage);
            }
        }

        private void HandleFailure(string roomCode, DataExceptions.DataAccessException exception)
        {
            _logger.Error(exception, LogMessages.CheckpointNotSavedLogMessage);
            _warnedByFailedRoom.TryAdd(roomCode, false);
        }
    }
}
