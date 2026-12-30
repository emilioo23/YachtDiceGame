using System;
using System.Globalization;
using System.Linq;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Game;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicGame = YachtDice.Server.Logic.Game;
    using LogicLogging = YachtDice.Server.Logic.Logging;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Closes the rooms that nobody uses: the ones that waited too long to start and the ones whose players did not
    /// come back to the game.
    /// </summary>
    public class RoomCleaner
    {
        private const int ExpiredRoomsCheckSeconds = 60;

        private readonly LogicRooms.IRoomCleanup _rooms;
        private readonly GameCoordinator _gameCoordinator;
        private readonly RoomNotifier _notifier;
        private readonly LogicLogging.AppLogger _logger = new LogicLogging.AppLogger(typeof(RoomCleaner));
        private LogicGame.TurnClock _expiredRoomsCheck;

        /// <summary>
        /// Initializes a new instance of the RoomCleaner class.
        /// </summary>
        /// <param name="rooms">The rules that close the rooms.</param>
        /// <param name="gameCoordinator">The games of the rooms.</param>
        /// <param name="notifier">Tells the players of a room when something changes in it.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomCleaner(LogicRooms.IRoomCleanup rooms, GameCoordinator gameCoordinator, RoomNotifier notifier)
        {
            _rooms = rooms
                ?? throw new ArgumentNullException(nameof(rooms), LogMessages.RoomCleanerNullDependencyMessage);
            _gameCoordinator = gameCoordinator
                ?? throw new ArgumentNullException(nameof(gameCoordinator),
                    LogMessages.RoomCleanerNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.RoomCleanerNullDependencyMessage);
        }

        /// <summary>
        /// Starts closing rooms. The server calls it once, before it receives players.
        /// </summary>
        public void Start()
        {
            _gameCoordinator.ReconnectTimeExpired += ForgetPlayerWhoDidNotReturn;
            _gameCoordinator.GameAnnulled += CloseAnnulledGame;
            _expiredRoomsCheck = StartExpiredRoomsCheck();
        }

        private void ForgetPlayerWhoDidNotReturn(LogicRooms.RoomMember member)
        {
            LogicRooms.RoomResult result = _rooms.ForgetAbsentPlayer(member);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.ForfeitLogFormat, result.Room.Id));
            }

            if (result.Status == LogicRooms.RoomStatus.Success
                && result.Room.IsEmpty
                && !result.Room.AbsentPlayers.Any())
            {
                _gameCoordinator.EndGame(member.RoomCode);
            }
        }

        private void CloseAnnulledGame(LogicRooms.RoomMember member)
        {
            LogicRooms.RoomResult result = _rooms.ForgetAbsentPlayers(member.RoomCode);

            if (result.Status == LogicRooms.RoomStatus.Success && result.Room.IsEmpty)
            {
                _gameCoordinator.EndGame(member.RoomCode);
            }
        }

        private LogicGame.TurnClock StartExpiredRoomsCheck()
        {
            return new LogicGame.TurnClock(
                LogicGame.TurnClock.NoTurnNumber,
                ExpiredRoomsCheckSeconds,
                CloseExpiredRooms);
        }

        private void CloseExpiredRooms()
        {
            try
            {
                foreach (LogicRooms.RoomDetails room in _rooms.CloseExpiredRooms(DateTime.UtcNow))
                {
                    _notifier.Broadcast(room, Contracts.RoomEventType.RoomClosed);

                    foreach (LogicRooms.RoomPlayer player in room.Players)
                    {
                        _notifier.Remove(new LogicRooms.RoomMember(room.Code, player.Id));
                    }

                    _logger.Info(string.Format(CultureInfo.InvariantCulture, LogMessages.ClosedRoomLogFormat, room.Id));
                }
            }
            finally
            {
                _expiredRoomsCheck.Dispose();
                _expiredRoomsCheck = StartExpiredRoomsCheck();
            }
        }
    }
}
