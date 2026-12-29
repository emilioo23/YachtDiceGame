using System;
using Xunit;
using YachtDice.Server.Contracts.Rooms;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services.Rooms;
using ComputerDifficulty = YachtDice.Server.Logic.Rooms.ComputerDifficulty;
using RoomMember = YachtDice.Server.Logic.Rooms.RoomMember;

namespace YachtDice.Server.Tests.Rooms
{
    /// <summary>
    /// What happens to the players of a room when the host expels one or gives the room to another.
    /// </summary>
    public class RoomModeratorTests
    {
        private const string FriendName = "Gabriel";
        private const string UnknownPlayerId = "unknown";
        private const int ComputerIndex = 2;

        private readonly RoomTestContext _context = new RoomTestContext();
        private readonly RoomModerator _moderator;

        /// <summary>
        /// Prepares a room with a host and a friend.
        /// </summary>
        public RoomModeratorTests()
        {
            _moderator = new RoomModerator(_context.Rooms, _context.Coordinator, _context.Notifier);
        }

        [Fact]
        public void Constructor_NullRooms_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new RoomModerator(null, _context.Coordinator, _context.Notifier));
        }

        [Fact]
        public void Constructor_NullGameCoordinator_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new RoomModerator(_context.Rooms, null, _context.Notifier));
        }

        [Fact]
        public void Constructor_NullNotifier_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new RoomModerator(_context.Rooms, _context.Coordinator, null));
        }

        [Fact]
        public void Kick_PlayerOfTheRoom_TellsTheExpelledPlayer()
        {
            _moderator.Kick(_context.Host, _context.Friend.PlayerId);

            Assert.Contains(RoomEventType.PlayerKicked, _context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void Kick_PlayerOfTheRoom_TellsTheOthers()
        {
            _moderator.Kick(_context.Host, _context.Friend.PlayerId);

            Assert.Contains(RoomEventType.PlayerKicked, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void Kick_ExpelledPlayer_StopsReceivingTheChangesOfTheRoom()
        {
            _moderator.Kick(_context.Host, _context.Friend.PlayerId);
            _context.FriendClient.ReceivedEvents.Clear();

            _context.Notifier.Broadcast(ReadRoom(), RoomEventType.PlayerJoined);

            Assert.Empty(_context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void Kick_AskedByAPlayerWhoIsNotTheHost_ReturnsNotHost()
        {
            RoomResult kickResult = _moderator.Kick(_context.Friend, _context.Host.PlayerId);

            Assert.Equal(RoomStatus.NotHost, kickResult.Status);
        }

        [Fact]
        public void Kick_AskedByAPlayerWhoIsNotTheHost_TellsNobody()
        {
            _moderator.Kick(_context.Friend, _context.Host.PlayerId);

            Assert.Empty(_context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void Kick_ComputerPlayer_TellsThatTheRoomChanged()
        {
            RoomResult added = _context.Rooms.AddComputer(_context.Host, ComputerDifficulty.Easy);
            string computerId = added.Room.Players[ComputerIndex].Id;

            _moderator.Kick(_context.Host, computerId);

            Assert.Contains(RoomEventType.SettingsChanged, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void TransferHost_PlayerOfTheRoom_TellsTheNewHost()
        {
            _moderator.TransferHost(_context.Host, _context.Friend.PlayerId);

            Assert.Contains(RoomEventType.HostChanged, _context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void TransferHost_UnknownPlayer_TellsNobody()
        {
            _moderator.TransferHost(_context.Host, UnknownPlayerId);

            Assert.Empty(_context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void IsComputer_PersonOfTheRoom_ReturnsFalse()
        {
            bool isComputer = _moderator.IsComputer(_context.Friend);

            Assert.False(isComputer);
        }

        [Fact]
        public void ReadDisplayName_PlayerOfTheRoom_ReturnsTheName()
        {
            string displayNameResult = _moderator.ReadDisplayName(_context.Friend);

            Assert.Equal(FriendName, displayNameResult);
        }

        [Fact]
        public void ReadDisplayName_UnknownPlayer_ReturnsAnEmptyText()
        {
            var unknown = new RoomMember(_context.Host.RoomCode, UnknownPlayerId);

            string displayName = _moderator.ReadDisplayName(unknown);

            Assert.Empty(displayName);
        }

        private RoomDetails ReadRoom()
        {
            return _context.Rooms.SetReady(_context.Host, true).Room;
        }
    }
}
