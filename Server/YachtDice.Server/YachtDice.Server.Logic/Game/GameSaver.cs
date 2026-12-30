using System;
using System.Collections.Concurrent;
using System.Globalization;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Logging;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Decides when each game is saved: the progress after every move, so it can go on after a restart of the
    /// server, and the result only once, when the game ends.
    /// </summary>
    public sealed class GameSaver
    {
        private readonly GameResultSaver _resultSaver;
        private readonly GameProgressSaver _progressSaver;
        private readonly GameProgressQueue _progressQueue = new GameProgressQueue();

        private readonly ConcurrentDictionary<string, RoomDetails> _startedRooms =
            new ConcurrentDictionary<string, RoomDetails>();

        private readonly ConcurrentDictionary<string, bool> _savedGames = new ConcurrentDictionary<string, bool>();
        private readonly AppLogger _logger;
        private volatile bool _isStopping;

        /// <summary>
        /// Initializes a saver without games.
        /// </summary>
        /// <param name="resultRecorder">Saves the result of each game that finishes.</param>
        /// <param name="checkpoints">Saves the games in progress for a restart of the server.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public GameSaver(IGameResultRecorder resultRecorder, IGameCheckpointService checkpoints)
        {
            if (resultRecorder == null)
            {
                throw new ArgumentNullException(nameof(resultRecorder), LogMessages.GameSaverNullDependencyMessage);
            }

            if (checkpoints == null)
            {
                throw new ArgumentNullException(nameof(checkpoints), LogMessages.GameSaverNullDependencyMessage);
            }

            _resultSaver = new GameResultSaver(resultRecorder, checkpoints, GameResultSaver.DefaultRetrySeconds);
            _progressSaver = new GameProgressSaver(checkpoints);
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Starts saving the game that a room just began.
        /// </summary>
        /// <param name="room">Room whose game just started.</param>
        /// <param name="snapshot">State of the new game.</param>
        public void Start(RoomDetails room, GameSnapshot snapshot)
        {
            Resume(room);
            _progressSaver.Start(room, snapshot);
        }

        /// <summary>
        /// Goes on with a game that was saved before the server stopped.
        /// </summary>
        /// <param name="room">Room of the restored game.</param>
        public void Resume(RoomDetails room)
        {
            _startedRooms[room.Code] = room;
            _savedGames.TryRemove(room.Code, out _);
        }

        /// <summary>
        /// Saves the current state of a game, or removes the saved one if the game finished, without making the
        /// players wait for the database. Nothing changes while the server is stopping, because the saved games
        /// are the ones that the next start restores.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="snapshot">State of the game.</param>
        /// <param name="onNotSaved">
        /// Action to run in another thread if the progress could not be saved and the players have not been warned
        /// yet.
        /// </param>
        public void SaveProgress(string roomCode, GameSnapshot snapshot, Action onNotSaved)
        {
            if (!_isStopping && snapshot.IsFinished)
            {
                _progressQueue.Add(roomCode, () => _progressSaver.Forget(roomCode));
            }
            else if (!_isStopping)
            {
                _progressQueue.Add(roomCode, () => SaveOrWarn(roomCode, snapshot, onNotSaved));
            }
        }

        /// <summary>
        /// Saves the result of a game that just ended. The next calls for the same game do nothing.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="snapshot">State of the game when it ended.</param>
        public void SaveResult(string roomCode, GameSnapshot snapshot)
        {
            bool isFirstTime = _savedGames.TryAdd(roomCode, true);

            if (isFirstTime && _startedRooms.TryGetValue(roomCode, out RoomDetails room))
            {
                string logFormat = snapshot.IsAnnulled ? LogMessages.AnnulledLogFormat : LogMessages.FinishedLogFormat;

                _logger.Info(string.Format(CultureInfo.InvariantCulture, logFormat, room.Id));
                _resultSaver.Save(new FinishedGame(roomCode, room.Settings, snapshot));
            }
        }

        /// <summary>
        /// Forgets the game of a room that closed and removes what was saved of it.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        public void End(string roomCode)
        {
            _startedRooms.TryRemove(roomCode, out _);
            _savedGames.TryRemove(roomCode, out _);

            if (!_isStopping)
            {
                _progressSaver.Forget(roomCode);
            }
        }

        /// <summary>
        /// Keeps the games as they are saved now, because the server is about to stop.
        /// </summary>
        public void KeepForRestart()
        {
            _isStopping = true;
        }

        private void SaveOrWarn(string roomCode, GameSnapshot snapshot, Action onNotSaved)
        {
            bool isWarningDue = _progressSaver.Save(roomCode, snapshot);

            if (isWarningDue)
            {
                onNotSaved();
            }
        }
    }
}
