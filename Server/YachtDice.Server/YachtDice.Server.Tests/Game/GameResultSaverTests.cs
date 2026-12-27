using System;
using System.Threading;
using Xunit;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// Result of a finished game when the database works, when it comes back later and when it never does. The
    /// tests do not wait between the attempts so they finish fast.
    /// </summary>
    public class GameResultSaverTests
    {
        private const string RoomCode = "ROOM01";
        private const string PlayerId = "player-1";
        private const string PlayerName = "Gabriel";
        private const int ExperienceGained = 280;
        private const int NoWaitSeconds = 0;
        private const int NoFailures = 0;
        private const int TwoFailures = 2;
        private const int OneAttempt = 1;
        private const int LongWaitMilliseconds = 5000;
        private const int ShortWaitMilliseconds = 500;

        private readonly InMemoryGameCheckpointCleaner _cleaner = new InMemoryGameCheckpointCleaner();
        private readonly GameSnapshot _snapshot = new GameSnapshot { IsFinished = true };

        /// <summary>
        /// Prepares a finished game with one player who earned experience.
        /// </summary>
        public GameResultSaverTests()
        {
            _snapshot.Players.Add(new PlayerSnapshot(PlayerId, PlayerName, true)
            {
                ExperienceGained = ExperienceGained
            });
        }

        [Fact]
        public void Save_DatabaseWorks_DoesNotMarkAFailure()
        {
            var recorder = new InMemoryGameResultRecorder(NoFailures);

            CreateSaver(recorder).Save(CreateGame());

            Assert.False(_snapshot.HasResultSaveFailed);
        }

        [Fact]
        public void Save_DatabaseWorks_SavesOnlyOnce()
        {
            var recorder = new InMemoryGameResultRecorder(NoFailures);

            CreateSaver(recorder).Save(CreateGame());
            Thread.Sleep(ShortWaitMilliseconds);

            Assert.Equal(OneAttempt, recorder.AttemptCount);
        }

        [Fact]
        public void Save_DatabaseFails_MarksThatTheResultIsNotSaved()
        {
            var recorder = new InMemoryGameResultRecorder(TwoFailures);

            CreateSaver(recorder).Save(CreateGame());

            Assert.True(_snapshot.HasResultSaveFailed);
        }

        [Fact]
        public void Save_DatabaseComesBack_SavesTheExperienceThatThePlayerEarned()
        {
            var recorder = new InMemoryGameResultRecorder(TwoFailures);
            Func<bool> isSaved = () => recorder.SavedGame != null;

            CreateSaver(recorder).Save(CreateGame());
            WaitUntil(isSaved);

            int experienceResult = recorder.SavedGame.Players[0].ExperienceGained;

            Assert.Equal(ExperienceGained, experienceResult);
        }

        [Fact]
        public void Save_DatabaseComesBack_RemovesTheGameInProgressOfTheRoom()
        {
            var recorder = new InMemoryGameResultRecorder(TwoFailures);
            Func<bool> isSaved = () => recorder.SavedGame != null;

            CreateSaver(recorder).Save(CreateGame());
            WaitUntil(isSaved);

            Assert.Equal(RoomCode, _cleaner.CleanedRoomCode);
        }

        [Fact]
        public void Save_DatabaseNeverComesBack_StopsAfterTheLastRetry()
        {
            var recorder = new InMemoryGameResultRecorder(int.MaxValue);
            int attemptsExpected = OneAttempt + GameResultSaver.MaxRetries;
            Func<bool> hasAllAttempts = () => recorder.AttemptCount >= attemptsExpected;

            CreateSaver(recorder).Save(CreateGame());
            WaitUntil(hasAllAttempts);
            Thread.Sleep(ShortWaitMilliseconds);

            int attemptsResult = recorder.AttemptCount;

            Assert.Equal(attemptsExpected, attemptsResult);
        }

        private static void WaitUntil(Func<bool> condition)
        {
            SpinWait.SpinUntil(condition, LongWaitMilliseconds);
        }

        private GameResultSaver CreateSaver(InMemoryGameResultRecorder recorder)
        {
            return new GameResultSaver(recorder, _cleaner, NoWaitSeconds);
        }

        private FinishedGame CreateGame()
        {
            return new FinishedGame(RoomCode, new RoomSettings(), _snapshot);
        }
    }
}
