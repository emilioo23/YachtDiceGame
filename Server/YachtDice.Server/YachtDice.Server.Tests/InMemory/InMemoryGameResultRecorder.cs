using System;
using System.Threading;
using YachtDice.Server.Data.Exceptions;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Rooms;

namespace YachtDice.Server.Tests.InMemory
{
    /// <summary>
    /// Recorder of results that fails the first times, like a database that is down and comes back later.
    /// </summary>
    internal sealed class InMemoryGameResultRecorder : IGameResultRecorder
    {
        private const string FailureMessage = "The database is down.";

        private readonly int _failureCount;
        private int _attemptCount;
        private volatile GameSnapshot _savedGame;

        /// <summary>
        /// Initializes the recorder with the number of times that it fails.
        /// </summary>
        /// <param name="failureCount">Attempts that fail before the first one that works.</param>
        public InMemoryGameResultRecorder(int failureCount)
        {
            _failureCount = failureCount;
        }

        /// <summary>
        /// Gets how many times a result was sent to be saved.
        /// </summary>
        public int AttemptCount => Volatile.Read(ref _attemptCount);

        /// <summary>
        /// Gets the last game that was saved, or null if none was.
        /// </summary>
        public GameSnapshot SavedGame => _savedGame;

        /// <inheritdoc />
        public void Record(RoomSettings settings, GameSnapshot snapshot)
        {
            int attempt = Interlocked.Increment(ref _attemptCount);

            if (attempt <= _failureCount)
            {
                throw new DataAccessException(FailureMessage);
            }

            _savedGame = snapshot;
        }
    }
}
