using System;
using System.Collections.Generic;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Logic.Logging;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Saves the result of the finished games. If the database fails, it keeps the result in memory and tries
    /// again every few seconds, up to <see cref="MaxRetries"/> times. The waiting results are saved one by one in
    /// a single timer, so two games of the same player never add their experience at the same time. A result that
    /// is still waiting when the server closes is lost.
    /// </summary>
    internal sealed class GameResultSaver
    {
        /// <summary>
        /// Seconds that the server waits before it tries to save a result again.
        /// </summary>
        public const int DefaultRetrySeconds = 30;

        /// <summary>
        /// How many times the server tries to save a result again before giving up.
        /// </summary>
        public const int MaxRetries = 20;

        private readonly IGameResultRecorder _resultRecorder;
        private readonly IGameCheckpointCleaner _checkpointCleaner;
        private readonly int _retrySeconds;
        private readonly object _syncRoot = new object();
        private readonly Queue<FinishedGame> _waitingGames = new Queue<FinishedGame>();
        private readonly AppLogger _logger;
        private TurnClock _retryClock;

        /// <summary>
        /// Initializes a saver without waiting results.
        /// </summary>
        /// <param name="resultRecorder">Saves the result of a game in the history.</param>
        /// <param name="checkpointCleaner">Removes the game in progress that stayed saved.</param>
        /// <param name="retrySeconds">Seconds to wait before trying again.</param>
        public GameResultSaver(
            IGameResultRecorder resultRecorder,
            IGameCheckpointCleaner checkpointCleaner,
            int retrySeconds)
        {
            _resultRecorder = resultRecorder
                ?? throw new ArgumentNullException(nameof(resultRecorder),
                    LogMessages.GameResultSaverNullDependencyMessage);
            _checkpointCleaner = checkpointCleaner
                ?? throw new ArgumentNullException(nameof(checkpointCleaner),
                    LogMessages.GameResultSaverNullDependencyMessage);
            _retrySeconds = retrySeconds;
            _logger = new AppLogger(GetType());
        }

        /// <summary>
        /// Saves the result of a game. If the database fails, it marks the game as not saved and tries again later.
        /// </summary>
        /// <param name="game">Game that just ended.</param>
        public void Save(FinishedGame game)
        {
            try
            {
                _resultRecorder.Record(game.Settings, game.Snapshot);
            }
            catch (DataAccessException ex)
            {
                _logger.Error(ex, LogMessages.ResultNotSavedLogMessage);
                game.Snapshot.MarkResultNotSaved();
                Wait(game);
            }
        }

        private void Wait(FinishedGame game)
        {
            lock (_syncRoot)
            {
                _waitingGames.Enqueue(game);

                if (_retryClock == null)
                {
                    StartClock();
                }
            }
        }

        private void StartClock()
        {
            _retryClock = new TurnClock(TurnClock.NoTurnNumber, _retrySeconds, RetryWaitingGames);
        }

        private void RetryWaitingGames()
        {
            try
            {
                int gameCount = CountWaitingGames();

                for (int gameIndex = 0; gameIndex < gameCount; gameIndex++)
                {
                    Retry(TakeWaitingGame());
                }
            }
            finally
            {
                RestartClock();
            }
        }

        private int CountWaitingGames()
        {
            int waitingCount;

            lock (_syncRoot)
            {
                waitingCount = _waitingGames.Count;
            }

            return waitingCount;
        }

        private FinishedGame TakeWaitingGame()
        {
            FinishedGame waitingGame;

            lock (_syncRoot)
            {
                waitingGame = _waitingGames.Dequeue();
            }

            return waitingGame;
        }

        private void RestartClock()
        {
            lock (_syncRoot)
            {
                _retryClock.Dispose();
                _retryClock = null;

                if (_waitingGames.Count > 0)
                {
                    StartClock();
                }
            }
        }

        private void Retry(FinishedGame game)
        {
            game.RetryCount++;

            try
            {
                _checkpointCleaner.RemoveIfForgotten(game.RoomCode);
                _resultRecorder.Record(game.Settings, game.Snapshot);
                _logger.Info(LogMessages.ResultSavedLaterLogMessage);
            }
            catch (DataAccessException ex)
            {
                bool canRetry = game.RetryCount < MaxRetries;

                _logger.Error(ex, canRetry ? LogMessages.ResultNotSavedLogMessage : LogMessages.ResultLostLogMessage);

                if (canRetry)
                {
                    Wait(game);
                }
            }
        }
    }
}
