using System;
using Xunit;
using YachtDice.Server.Contracts.Rooms;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services.Rooms;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Rooms
{
    /// <summary>
    /// What the players of a room are told when someone enters, leaves or loses the connection.
    /// </summary>
    public class RoomMembershipTests
    {
        private const string FriendName = "Gabriel";
        private const string NewPlayerName = "Laura";
        private const int OneSeat = 1;

        private readonly RoomTestContext _context = new RoomTestContext();
        private readonly RoomMembership _membership;

        /// <summary>
        /// Prepares a room with a host and a friend.
        /// </summary>
        public RoomMembershipTests()
        {
            _membership = new RoomMembership(_context.Rooms, _context.Coordinator, _context.Notifier);
        }

        [Fact]
        public void Constructor_NullRooms_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new RoomMembership(null, _context.Coordinator, _context.Notifier));
        }

        [Fact]
        public void Constructor_NullGameCoordinator_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new RoomMembership(_context.Rooms, null, _context.Notifier));
        }

        [Fact]
        public void Constructor_NullNotifier_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new RoomMembership(_context.Rooms, _context.Coordinator, null));
        }

        [Fact]
        public void Create_NewRoom_ReturnsTheIdentifierOfTheHost()
        {
            RoomResult createdRoom = _membership.Create(NewPlayerName);

            Assert.Equal(createdRoom.Room.HostId, createdRoom.PlayerId);
        }

        [Fact]
        public void AnnounceEntry_NewPlayer_TellsTheOthers()
        {
            RoomResult entered = _membership.Join(_context.Host.RoomCode, NewPlayerName);

            _membership.AnnounceEntry(entered);

            Assert.Contains(RoomEventType.PlayerJoined, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void AnnounceEntry_PlayerWhoComesBackToTheGame_TellsThatThePlayerReturned()
        {
            StartGame();
            _membership.Disconnect(_context.Friend, _context.FriendClient);
            RoomResult entered = _membership.Join(_context.Host.RoomCode, FriendName);

            _membership.AnnounceEntry(entered);

            Assert.Contains(RoomEventType.PlayerReturned, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void Leave_PlayerWhoIsNotTheHost_TellsTheHost()
        {
            _membership.Leave(_context.Friend);

            Assert.Contains(RoomEventType.PlayerLeft, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void Leave_Host_TellsThatTheHostChanged()
        {
            _membership.Leave(_context.Host);

            Assert.Contains(RoomEventType.HostChanged, _context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void Leave_PlayerWhoLeft_ReceivesNothing()
        {
            _membership.Leave(_context.Friend);

            Assert.Empty(_context.FriendClient.ReceivedEvents);
        }

        [Fact]
        public void Leave_PlayerWhoAlreadyLeft_ReturnsAFailure()
        {
            _membership.Leave(_context.Friend);

            RoomResult left = _membership.Leave(_context.Friend);

            Assert.NotEqual(RoomStatus.Success, left.Status);
        }

        [Fact]
        public void Disconnect_DuringTheGame_TellsThatThePlayerLostTheConnection()
        {
            StartGame();

            _membership.Disconnect(_context.Friend, _context.FriendClient);

            Assert.Contains(RoomEventType.PlayerDisconnected, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void Disconnect_AfterAnEventThatDidNotReachThePlayer_ReturnsSuccess()
        {
            StartGame();
            _context.FriendClient.IsOpen = false;
            _membership.Disconnect(_context.Host, _context.HostClient);

            RoomResult roomResult = _membership.Disconnect(_context.Friend, _context.FriendClient);

            Assert.Equal(RoomStatus.Success, roomResult.Status);
        }

        [Fact]
        public void Disconnect_OldChannelOfAPlayerWhoCameBack_KeepsThePlayer()
        {
            _membership.Subscribe(_context.Friend, new FakeRoomCallback());

            _membership.Disconnect(_context.Friend, _context.FriendClient);

            Assert.True(_context.Rooms.TryGetPlayer(_context.Friend, out _));
        }

        [Fact]
        public void DisconnectFromGames_PlayerInsideAGame_TellsThatThePlayerLostTheConnection()
        {
            StartGame();

            RoomEventType eventExpected = RoomEventType.PlayerDisconnected;

            _membership.DisconnectFromGames(FriendName);

            Assert.Contains(eventExpected, _context.HostClient.ReceivedEvents);
        }

        [Fact]
        public void DisconnectFromGames_PlayerInsideAGame_ReturnsTheRoomOfTheGame()
        {
            StartGame();

            int roomCountResult = _membership.DisconnectFromGames(FriendName).Count;

            Assert.Equal(OneSeat, roomCountResult);
        }

        [Fact]
        public void DisconnectFromGames_PlayerInsideAGame_LetsThePlayerComeBack()
        {
            StartGame();

            string roomCodeExpected = _context.Host.RoomCode;

            _membership.DisconnectFromGames(FriendName);

            string roomCodeResult = _context.Rooms.FindPendingRoomCode(FriendName);
            Assert.Equal(roomCodeExpected, roomCodeResult);
        }

        [Fact]
        public void FindWaitingSeats_PlayerInsideARoom_ReturnsThePlace()
        {
            int seatCountResult = _membership.FindWaitingSeats(FriendName).Count;

            Assert.Equal(OneSeat, seatCountResult);
        }

        private void StartGame()
        {
            _context.Rooms.SetReady(_context.Friend, true);
            _context.Coordinator.StartGame(_context.Rooms.StartGame(_context.Host).Room);
        }
    }
}
