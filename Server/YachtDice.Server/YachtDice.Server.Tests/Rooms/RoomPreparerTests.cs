using System;
using Xunit;
using YachtDice.Server.Contracts.Rooms;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services.Rooms;
using ComputerDifficulty = YachtDice.Server.Logic.Rooms.ComputerDifficulty;
using GameSpeed = YachtDice.Server.Logic.Rooms.GameSpeed;
using RoomSettings = YachtDice.Server.Logic.Rooms.RoomSettings;

namespace YachtDice.Server.Tests.Rooms
{
    /// <summary>
    /// What the players of a room are told while the room is set up and when its game starts.
    /// </summary>
    public class RoomPreparerTests
    {
        private const int NewCapacity = 3;

        private readonly RoomTestContext _context = new RoomTestContext();
        private readonly RoomPreparer _preparer;

        /// <summary>
        /// Prepares a room with a host and a friend.
        /// </summary>
        public RoomPreparerTests()
        {
            _preparer = new RoomPreparer(_context.Rooms, _context.Coordinator, _context.Notifier);
        }

        [Fact]
        public void Constructor_NullRooms_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new RoomPreparer(null, _context.Coordinator, _context.Notifier));
        }

        [Fact]
        public void Constructor_NullGameCoordinator_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new RoomPreparer(_context.Rooms, null, _context.Notifier));
        }

        [Fact]
        public void Constructor_NullNotifier_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new RoomPreparer(_context.Rooms, _context.Coordinator, null));
        }

        [Fact]
        public void UpdateSettings_AskedByTheHost_TellsTheOthers()
        {
            _preparer.UpdateSettings(_context.Host, CreateSettings());

            Assert.Contains(RoomEventType.SettingsChanged, _context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void UpdateSettings_AskedByAnotherPlayer_ReturnsNotHost()
        {
            RoomStatus statusResult = _preparer.UpdateSettings(_context.Friend, CreateSettings());

            Assert.Equal(RoomStatus.NotHost, statusResult);
        }

        [Fact]
        public void UpdateSettings_AskedByAnotherPlayer_TellsNobody()
        {
            _preparer.UpdateSettings(_context.Friend, CreateSettings());

            Assert.Empty(_context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void SetReady_PlayerOfTheRoom_TellsTheHost()
        {
            _preparer.SetReady(_context.Friend, true);

            Assert.Contains(RoomEventType.ReadyChanged, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void AddComputer_AskedByTheHost_TellsTheOthers()
        {
            _preparer.AddComputer(_context.Host, ComputerDifficulty.Easy);

            Assert.Contains(RoomEventType.PlayerJoined, _context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void AddComputer_AskedByAnotherPlayer_TellsNobody()
        {
            _preparer.AddComputer(_context.Friend, ComputerDifficulty.Easy);

            Assert.Empty(_context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void StartGame_EveryoneReady_TellsThePlayers()
        {
            _preparer.SetReady(_context.Friend, true);

            _preparer.StartGame(_context.Host);

            Assert.Contains(RoomEventType.GameStarted, _context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void StartGame_PlayerNotReady_ReturnsPlayersNotReady()
        {
            RoomStatus statusResult = _preparer.StartGame(_context.Host);

            Assert.Equal(RoomStatus.PlayersNotReady, statusResult);
        }

        private static RoomSettings CreateSettings()
        {
            return new RoomSettings { MaxPlayers = NewCapacity, IsPrivate = false, Speed = GameSpeed.Normal };
        }
    }
}
