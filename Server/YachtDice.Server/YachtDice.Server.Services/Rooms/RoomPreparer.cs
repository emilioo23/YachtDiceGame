using System;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Game;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Sets a room up before its game and starts it. Every change is told to the players of the room.
    /// </summary>
    public class RoomPreparer
    {
        private readonly LogicRooms.IRoomPreparation _rooms;
        private readonly GameCoordinator _gameCoordinator;
        private readonly RoomNotifier _notifier;

        /// <summary>
        /// Initializes a new instance of the RoomPreparer class.
        /// </summary>
        /// <param name="rooms">Steps of the rooms before their game.</param>
        /// <param name="gameCoordinator">The games of the rooms.</param>
        /// <param name="notifier">Tells the players of a room when something changes in it.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomPreparer(LogicRooms.IRoomPreparation rooms, GameCoordinator gameCoordinator, RoomNotifier notifier)
        {
            _rooms = rooms
                ?? throw new ArgumentNullException(nameof(rooms), LogMessages.RoomPreparerNullDependencyMessage);
            _gameCoordinator = gameCoordinator
                ?? throw new ArgumentNullException(nameof(gameCoordinator),
                    LogMessages.RoomPreparerNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.RoomPreparerNullDependencyMessage);
        }

        /// <summary>
        /// Changes the options of the room.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome of the change.</returns>
        public LogicRooms.RoomStatus UpdateSettings(LogicRooms.RoomMember member, LogicRooms.RoomSettings settings)
        {
            LogicRooms.RoomResult result = _rooms.UpdateSettings(member, settings);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                _notifier.Broadcast(result.Room, Contracts.RoomEventType.SettingsChanged);
            }

            return result.Status;
        }

        /// <summary>
        /// Saves whether a player is ready to start.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>Outcome of the change.</returns>
        public LogicRooms.RoomStatus SetReady(LogicRooms.RoomMember member, bool isReady)
        {
            LogicRooms.RoomResult result = _rooms.SetReady(member, isReady);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                _notifier.Broadcast(result.Room, Contracts.RoomEventType.ReadyChanged);
            }

            return result.Status;
        }

        /// <summary>
        /// Adds a computer player to the room.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change.</returns>
        public LogicRooms.RoomStatus AddComputer(
            LogicRooms.RoomMember member,
            LogicRooms.ComputerDifficulty difficulty)
        {
            LogicRooms.RoomResult result = _rooms.AddComputer(member, difficulty);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                _notifier.Broadcast(result.Room, Contracts.RoomEventType.PlayerJoined);
            }

            return result.Status;
        }

        /// <summary>
        /// Starts the game of the room and tells everyone. The players who did not confirm stay out of it.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>Outcome of the change.</returns>
        public LogicRooms.RoomStatus StartGame(LogicRooms.RoomMember member)
        {
            LogicRooms.RoomResult result = _rooms.StartGame(member);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                _gameCoordinator.StartGame(result.Room);
                TellLeftOutPlayers(result);
                _notifier.Broadcast(result.Room, Contracts.RoomEventType.GameStarted);
            }

            return result.Status;
        }

        private void TellLeftOutPlayers(LogicRooms.RoomResult result)
        {
            foreach (string playerId in result.LeftOutPlayerIds)
            {
                _notifier.TellRemovedPlayer(
                    result.Room,
                    new LogicRooms.RoomMember(result.Room.Code, playerId),
                    Contracts.RoomEventType.LeftOutOfGame);
            }
        }
    }
}
