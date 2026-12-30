using System;
using System.Collections.Generic;
using System.Linq;

namespace YachtDice.Server.Logic.Game
{
    /// <summary>
    /// Saves the progress of the games in another thread, so the players do not wait for the database after each
    /// move. The saves run one by one. Only the newest one of each room waits, because it replaces the others.
    /// </summary>
    internal sealed class GameProgressQueue
    {
        private const int NoWaitSeconds = 0;

        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, Action> _waitingSaves =
            new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        private TurnClock _saveClock;

        /// <summary>
        /// Adds a save, which replaces the one of the same room that is still waiting.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="saveProgress">Saves the progress of the game of the room.</param>
        public void Add(string roomCode, Action saveProgress)
        {
            lock (_syncRoot)
            {
                _waitingSaves[roomCode] = saveProgress;

                if (_saveClock == null)
                {
                    StartClock();
                }
            }
        }

        private void StartClock()
        {
            _saveClock = new TurnClock(TurnClock.NoTurnNumber, NoWaitSeconds, RunWaitingSaves);
        }

        private void RunWaitingSaves()
        {
            try
            {
                foreach (Action saveProgress in TakeWaitingSaves())
                {
                    saveProgress();
                }
            }
            finally
            {
                RestartClock();
            }
        }

        private List<Action> TakeWaitingSaves()
        {
            List<Action> saves;

            lock (_syncRoot)
            {
                saves = _waitingSaves.Values.ToList();
                _waitingSaves.Clear();
            }

            return saves;
        }

        private void RestartClock()
        {
            lock (_syncRoot)
            {
                _saveClock.Dispose();
                _saveClock = null;

                if (_waitingSaves.Count > 0)
                {
                    StartClock();
                }
            }
        }
    }
}
