using System.Collections.Generic;
using YachtDice.Server.Logic.Game;
using YachtDice.Server.Logic.Moderation;
using YachtDice.Server.Logic.Rooms;
using YachtDice.Server.Services.Game;
using YachtDice.Server.Services.Rooms;
using YachtDice.Server.Tests.InMemory;

namespace YachtDice.Server.Tests.Rooms
{
    /// <summary>
    /// Room with a host and a friend who are connected, and the components that the room services share.
    /// </summary>
    internal sealed class RoomTestContext
    {
        private const string HostName = "Emilio";
        private const string FriendName = "Gabriel";
        private const int NoFailures = 0;
        private const int TurnSeconds = 60;

        /// <summary>
        /// Prepares the room.
        /// </summary>
        public RoomTestContext()
        {
            var secondsBySpeed = new Dictionary<GameSpeed, int>
            {
                { GameSpeed.Normal, TurnSeconds },
                { GameSpeed.Fast, TurnSeconds }
            };
            var games = new GameManager(new InMemoryDieRoller(new int[0]), new TurnDuration(secondsBySpeed));
            var checkpoints = new GameCheckpointService(
                new InMemoryPlayerRepository(),
                new InMemoryGameCheckpointRepository());
            var saver = new GameSaver(new InMemoryGameResultRecorder(NoFailures), checkpoints);

            Coordinator = new GameCoordinator(games, saver, checkpoints);
            Notifier = new RoomNotifier(new FakeRoomChannelState());

            RoomResult created = Rooms.CreateRoom(HostName);

            Host = new RoomMember(created.Room.Code, created.PlayerId);
            Friend = new RoomMember(created.Room.Code, Rooms.Join(created.Room.Code, FriendName).PlayerId);
            Notifier.Register(Host, HostClient);
            Notifier.Register(Friend, FriendClient);
        }

        /// <summary>
        /// Gets the rules of the rooms.
        /// </summary>
        public RoomManager Rooms { get; } =
            new RoomManager(new InMemoryAvatarLookup(), new OffensiveWordFilter(new string[0]));

        /// <summary>
        /// Gets the games of the rooms.
        /// </summary>
        public GameCoordinator Coordinator { get; }

        /// <summary>
        /// Gets what tells the players that the room changed.
        /// </summary>
        public RoomNotifier Notifier { get; }

        /// <summary>
        /// Gets the place of the host.
        /// </summary>
        public RoomMember Host { get; }

        /// <summary>
        /// Gets the place of the friend.
        /// </summary>
        public RoomMember Friend { get; }

        /// <summary>
        /// Gets the client of the host.
        /// </summary>
        public FakeRoomCallback HostClient { get; } = new FakeRoomCallback();

        /// <summary>
        /// Gets the client of the friend.
        /// </summary>
        public FakeRoomCallback FriendClient { get; } = new FakeRoomCallback();
    }
}
