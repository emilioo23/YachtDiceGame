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
    /// Warning for the players when the progress of their game cannot be saved.
    /// </summary>
    public class GameProgressSaverTests
    {
        private const string HostName = "Emilio";
        private const string FriendName = "Gabriel";
        private const int HostAccountId = 1;
        private const int FriendAccountId = 2;
        private const int FirstVersion = 1;
        private const int SecondVersion = 2;
        private const int ThirdVersion = 3;

        private readonly InMemoryGameCheckpointRepository _checkpoints = new InMemoryGameCheckpointRepository();
        private readonly GameProgressSaver _saver;
        private readonly RoomDetails _room;

        /// <summary>
        /// Prepares a room with two registered players.
        /// </summary>
        public GameProgressSaverTests()
        {
            var players = new InMemoryPlayerRepository();
            var roomManager = new RoomManager(new InMemoryAvatarLookup(), new OffensiveWordFilter(new string[0]));

            players.Add(new Player { Id = HostAccountId, DisplayName = HostName });
            players.Add(new Player { Id = FriendAccountId, DisplayName = FriendName });
            _saver = new GameProgressSaver(new GameCheckpointService(players, _checkpoints));
            _room = roomManager.Join(roomManager.CreateRoom(HostName).Room.Code, FriendName).Room;
        }

        [Fact]
        public void Save_DatabaseWorks_DoesNotAskForAWarning()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            bool isWarningDue = _saver.Save(_room.Code, CreateSnapshot(SecondVersion));

            Assert.False(isWarningDue);
        }

        [Fact]
        public void Save_DatabaseFails_AsksForAWarning()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _checkpoints.IsBroken = true;

            bool isWarningDue = _saver.Save(_room.Code, CreateSnapshot(SecondVersion));

            Assert.True(isWarningDue);
        }

        [Fact]
        public void Save_DatabaseFailsTwice_AsksForOnlyOneWarning()
        {
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _checkpoints.IsBroken = true;
            _saver.Save(_room.Code, CreateSnapshot(SecondVersion));

            bool isWarningDue = _saver.Save(_room.Code, CreateSnapshot(ThirdVersion));

            Assert.False(isWarningDue);
        }

        [Fact]
        public void Save_DatabaseFailedWhenTheGameStarted_AsksForAWarning()
        {
            _checkpoints.IsBroken = true;
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            bool isWarningDue = _saver.Save(_room.Code, CreateSnapshot(SecondVersion));

            Assert.True(isWarningDue);
        }

        [Fact]
        public void Save_DatabaseFailsInTheNextGameOfTheRoom_AsksForAWarningAgain()
        {
            _checkpoints.IsBroken = true;
            _saver.Start(_room, CreateSnapshot(FirstVersion));
            _saver.Save(_room.Code, CreateSnapshot(SecondVersion));
            _saver.Forget(_room.Code);
            _saver.Start(_room, CreateSnapshot(FirstVersion));

            bool isWarningDue = _saver.Save(_room.Code, CreateSnapshot(SecondVersion));

            Assert.True(isWarningDue);
        }

        private static GameSnapshot CreateSnapshot(int version)
        {
            return new GameSnapshot { Version = version };
        }
    }
}
