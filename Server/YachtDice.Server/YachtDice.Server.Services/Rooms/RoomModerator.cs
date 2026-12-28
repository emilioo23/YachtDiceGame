using System;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Game;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Applies what the host decides about the other players of the room: expelling one or giving the room to
    /// another.
    /// </summary>
    public class RoomModerator
    {
        private readonly LogicRooms.IRoomOperations _rooms;
        private readonly GameCoordinator _gameCoordinator;
        private readonly RoomNotifier _notifier;

        /// <summary>
        /// Initializes a new instance of the RoomModerator class.
        /// </summary>
        /// <param name="rooms">The rules and the state of the rooms.</param>
        /// <param name="gameCoordinator">The games of the rooms.</param>
        /// <param name="notifier">Tells the players of a room when something changes in it.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomModerator(LogicRooms.IRoomOperations rooms, GameCoordinator gameCoordinator, RoomNotifier notifier)
        {
            _rooms = rooms
                ?? throw new ArgumentNullException(nameof(rooms), LogMessages.RoomModeratorNullDependencyMessage);
            _gameCoordinator = gameCoordinator
                ?? throw new ArgumentNullException(nameof(gameCoordinator),
                    LogMessages.RoomModeratorNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.RoomModeratorNullDependencyMessage);
        }

        /// <summary>
        /// Takes a player out of the room and tells everyone. The game of the room continues without the player.
        /// </summary>
        /// <param name="host">Room and identifier of the player who asks for the change.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome and state of the room.</returns>
        public LogicRooms.RoomResult Kick(LogicRooms.RoomMember host, string targetPlayerId)
        {
            var expelled = new LogicRooms.RoomMember(host.RoomCode, targetPlayerId);
            bool isComputer = IsComputer(expelled);
            LogicRooms.RoomResult result = _rooms.KickPlayer(host, targetPlayerId);

            if (result.Status == LogicRooms.RoomStatus.Success && isComputer)
            {
                _notifier.Broadcast(result.Room, Contracts.RoomEventType.SettingsChanged);
            }
            else if (result.Status == LogicRooms.RoomStatus.Success)
            {
                AnnounceExpulsion(result.Room, expelled);
            }

            return result;
        }

        /// <summary>
        /// Makes another player of the room the host and tells everyone.
        /// </summary>
        /// <param name="host">Room and identifier of the player who asks for the change.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome and state of the room.</returns>
        public LogicRooms.RoomResult TransferHost(LogicRooms.RoomMember host, string newHostId)
        {
            LogicRooms.RoomResult result = _rooms.TransferHost(host, newHostId);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                _notifier.Broadcast(result.Room, Contracts.RoomEventType.HostChanged);
            }

            return result;
        }

        /// <summary>
        /// Indicates whether a player of the room is the computer.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>True if the player is the computer.</returns>
        public bool IsComputer(LogicRooms.RoomMember member)
        {
            return _rooms.TryGetPlayer(member, out LogicRooms.RoomPlayer player) && player.IsComputer;
        }

        /// <summary>
        /// Reads the name of a player.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>The name, or an empty text if the player is not inside.</returns>
        public string ReadDisplayName(LogicRooms.RoomMember member)
        {
            return LogicRooms.RoomPlayerNames.Read(_rooms, member);
        }

        private void AnnounceExpulsion(LogicRooms.RoomDetails room, LogicRooms.RoomMember expelled)
        {
            _notifier.TellRemovedPlayer(room, expelled, Contracts.RoomEventType.PlayerKicked);
            _gameCoordinator.PlayerRemoved(expelled);
            _notifier.Broadcast(room, Contracts.RoomEventType.PlayerKicked);
        }
    }
}
