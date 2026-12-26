using System;
using Xunit;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services;
using YachtDice.Server.Tests.InMemory;
using Player = YachtDice.Server.Data.Player;

namespace YachtDice.Server.Tests.Game
{
    /// <summary>
    /// When the progress and the result of a game are saved, and what happens while the server is stopping.
    /// </summary>
    public class GameSaverTests
    {
        private const string HostName = "Emilio";
        private const string FriendName = "Gabriel";
        private const int HostAccountId = 1;
        private const int FriendAccountId = 2;
        private const int FirstVersion = 1;
        private const int SecondVersion = 2;
        private const int NoFailures = 0;
        private const int OneAttempt = 1;
        private const int TwoAttempts = 2;

        private readonly InMemoryGameCheckpointRepository _checkpoints = new InMemoryGameCheckpointRepository();
        private readonly InMemoryGameResultRecorder _recorder = new InMemoryGameResultRecorder(NoFailures);
        private readonly GameCheckpointService _checkpointService;
        private readonly GameSaver _saver;
        private readonly RoomDetails _room;

        /// <summary>
        /// Prepares a room with two registered players.
        /// </summary>
        public GameSaverTests()
        {
            var players = new InMemoryPlayerRepository();
            var roomManager = new RoomManager(new InMemoryAvatarLookup(), new OffensiveWordFilter(new string[0]));

            players.Add(new Player { Id = HostAccountId, DisplayName = HostName });
            players.Add(new Player { Id = FriendAccountId, DisplayName = FriendName });
            _checkpointService = new GameCheckpointService(players, _checkpoints);
            _saver = new GameSaver(_recorder, _checkpointService);
            _room = roomManager.Join(roomManager.CreateRoom(HostName).Room.Code, FriendName).Room;
        }

        [Fact]
        public void Constructor_NullResultRecorder_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new GameSaver(null, _checkpointService));
        }

        [Fact]
        public void Constructor_NullCheckpoints_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new GameSaver(_recorder, null));
        }

        [Fact]
        public void SaveProgress_GameInProgress_SavesTheNewState()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            _saver.SaveProgress(_room.Code, CreateSnapshot(SecondVersion));

            Assert.Equal(TwoAttempts, _checkpoints.SaveCount);
        }

        [Fact]
        public void SaveProgress_FinishedGame_RemovesTheSavedGame()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            _saver.SaveProgress(_room.Code, CreateFinishedSnapshot());

            Assert.Null(_checkpoints.Find(_room.Code));
        }

        [Fact]
        public void SaveProgress_ServerStopping_KeepsTheSavedGame()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _saver.KeepForRestart();

            _saver.SaveProgress(_room.Code, CreateFinishedSnapshot());

            Assert.NotNull(_checkpoints.Find(_room.Code));
        }

        [Fact]
        public void SaveProgress_DatabaseFails_AsksForAWarning()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _checkpoints.IsBroken = true;

            bool isWarningDue = _saver.SaveProgress(_room.Code, CreateSnapshot(SecondVersion));

            Assert.True(isWarningDue);
        }

        [Fact]
        public void SaveResult_SameGameTwice_SavesItOnce()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            _saver.SaveResult(_room.Code, CreateFinishedSnapshot());
            _saver.SaveResult(_room.Code, CreateFinishedSnapshot());

            Assert.Equal(OneAttempt, _recorder.AttemptCount);
        }

        [Fact]
        public void SaveResult_SecondGameOfTheRoom_SavesBoth()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _saver.SaveResult(_room.Code, CreateFinishedSnapshot());
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            _saver.SaveResult(_room.Code, CreateFinishedSnapshot());

            Assert.Equal(TwoAttempts, _recorder.AttemptCount);
        }

        [Fact]
        public void SaveResult_RestoredGame_SavesTheResult()
        {
            _saver.Resume(_room);

            _saver.SaveResult(_room.Code, CreateFinishedSnapshot());

            Assert.NotNull(_recorder.SavedGame);
        }

        [Fact]
        public void End_RoomClosed_RemovesTheSavedGame()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            _saver.End(_room.Code);

            Assert.Null(_checkpoints.Find(_room.Code));
        }

        [Fact]
        public void End_ServerStopping_KeepsTheSavedGame()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _saver.KeepForRestart();

            _saver.End(_room.Code);

            Assert.NotNull(_checkpoints.Find(_room.Code));
        }

        private static GameSnapshot CreateSnapshot(int version)
        {
            return new GameSnapshot { Version = version };
        }

        private static GameSnapshot CreateFinishedSnapshot()
        {
            return new GameSnapshot { Version = SecondVersion, IsFinished = true };
        }
    }
}
