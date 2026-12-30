using System;
using System.Collections.Generic;
using YachtDice.Server.Data.Logging;
using YachtDice.Server.Services.Game;

namespace YachtDice.Server.Services.Rooms
{
    using Contracts = YachtDice.Server.Contracts.Rooms;
    using LogicRooms = YachtDice.Server.Logic.Rooms;

    /// <summary>
    /// Puts the players inside the rooms and takes them out, and keeps the games and the other players of the room
    /// up to date.
    /// </summary>
    public class RoomMembership
    {
        private readonly LogicRooms.IRoomOperations _rooms;
        private readonly GameCoordinator _gameCoordinator;
        private readonly RoomNotifier _notifier;

        /// <summary>
        /// Initializes a new instance of the RoomMembership class.
        /// </summary>
        /// <param name="rooms">The rules and the state of the rooms.</param>
        /// <param name="gameCoordinator">The games of the rooms.</param>
        /// <param name="notifier">Tells the players of a room when something changes in it.</param>
        /// <exception cref="ArgumentNullException">Any of the parameters is null.</exception>
        public RoomMembership(LogicRooms.IRoomOperations rooms, GameCoordinator gameCoordinator, RoomNotifier notifier)
        {
            _rooms = rooms
                ?? throw new ArgumentNullException(nameof(rooms), LogMessages.RoomMembershipNullDependencyMessage);
            _gameCoordinator = gameCoordinator
                ?? throw new ArgumentNullException(nameof(gameCoordinator),
                    LogMessages.RoomMembershipNullDependencyMessage);
            _notifier = notifier
                ?? throw new ArgumentNullException(nameof(notifier), LogMessages.RoomMembershipNullDependencyMessage);
        }

        /// <summary>
        /// Creates a room with the player as its host.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The new room and the identifier of the player.</returns>
        public LogicRooms.RoomResult Create(string displayName)
        {
            return _rooms.CreateRoom(displayName);
        }

        /// <summary>
        /// Puts a player inside the room that has the code.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>Outcome and state of the room.</returns>
        public LogicRooms.RoomResult Join(string roomCode, string displayName)
        {
            return _rooms.Join(roomCode, displayName);
        }

        /// <summary>
        /// Puts a player inside a room of the list.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <param name="roomAccess">Room of the list and its code.</param>
        /// <returns>Outcome and state of the room.</returns>
        public LogicRooms.RoomResult JoinListed(string displayName, LogicRooms.RoomAccess roomAccess)
        {
            return _rooms.JoinListed(displayName, roomAccess);
        }

        /// <summary>
        /// Saves the channel of a player who entered.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Channel of the player.</param>
        public void Subscribe(LogicRooms.RoomMember member, Contracts.IRoomCallback callback)
        {
            _notifier.Register(member, callback);
        }

        /// <summary>
        /// Tells the room that a player entered and, if the player came back to a game, continues it.
        /// </summary>
        /// <param name="entryResult">Outcome of the entry of the player.</param>
        public void AnnounceEntry(LogicRooms.RoomResult entryResult)
        {
            ResumeGameIfReturned(entryResult);
            _notifier.Broadcast(entryResult.Room, GetJoinEventType(entryResult));
        }

        /// <summary>
        /// Takes out a player who decided to leave.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>Outcome and state of the room.</returns>
        public LogicRooms.RoomResult Leave(LogicRooms.RoomMember member)
        {
            _notifier.Remove(member);

            LogicRooms.RoomResult result = _rooms.Leave(member);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                UpdateGameAfterLeave(result, member);
            }

            if (result.Status == LogicRooms.RoomStatus.Success && !result.Room.IsEmpty)
            {
                _notifier.Broadcast(result.Room, GetLeaveEventType(result));
            }

            return result;
        }

        /// <summary>
        /// Takes out a player who lost the connection. The channel that ended is ignored if the player already came
        /// back with another one.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="callback">Channel that ended.</param>
        /// <returns>Outcome and state of the room.</returns>
        public LogicRooms.RoomResult Disconnect(LogicRooms.RoomMember member, Contracts.IRoomCallback callback)
        {
            LogicRooms.RoomResult result = LogicRooms.RoomResult.CreateFailed(LogicRooms.RoomStatus.PlayerNotFound);

            if (_notifier.RemoveIfCurrent(member, callback))
            {
                result = TakeOutDisconnected(member);
            }

            return result;
        }

        /// <summary>
        /// Finds the rooms where the player still has a place although the game has not started.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The places of the player.</returns>
        public List<LogicRooms.RoomMember> FindWaitingSeats(string displayName)
        {
            return _rooms.FindWaitingSeats(displayName);
        }

        /// <summary>
        /// Takes the player out of the games in progress, as if the connection was lost, because the account
        /// entered in another window. The player can come back to the game from the new window.
        /// </summary>
        /// <param name="displayName">Name of the player.</param>
        /// <returns>The identifiers of the rooms that the player was taken out of.</returns>
        public IReadOnlyList<string> DisconnectFromGames(string displayName)
        {
            var roomIds = new List<string>();

            foreach (LogicRooms.RoomMember seat in _rooms.FindGameSeats(displayName))
            {
                _notifier.Remove(seat);

                LogicRooms.RoomResult result = TakeOutDisconnected(seat);

                if (result.Status == LogicRooms.RoomStatus.Success)
                {
                    roomIds.Add(result.Room.Id);
                }
            }

            return roomIds;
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

        private static Contracts.RoomEventType GetJoinEventType(LogicRooms.RoomResult result)
        {
            Contracts.RoomEventType eventType = Contracts.RoomEventType.PlayerJoined;

            if (result.HasReturned)
            {
                eventType = Contracts.RoomEventType.PlayerReturned;
            }

            return eventType;
        }

        private static Contracts.RoomEventType GetLeaveEventType(LogicRooms.RoomResult result)
        {
            Contracts.RoomEventType eventType = Contracts.RoomEventType.PlayerLeft;

            if (result.Room.IsStarted)
            {
                eventType = Contracts.RoomEventType.PlayerDisconnected;
            }
            else if (result.HasHostChanged)
            {
                eventType = Contracts.RoomEventType.HostChanged;
            }

            return eventType;
        }

        private LogicRooms.RoomResult TakeOutDisconnected(LogicRooms.RoomMember member)
        {
            LogicRooms.RoomResult result = _rooms.Disconnect(member);

            if (result.Status == LogicRooms.RoomStatus.Success)
            {
                UpdateGameAfterDisconnect(result, member);
            }

            if (result.Status == LogicRooms.RoomStatus.Success && !result.Room.IsEmpty)
            {
                _notifier.Broadcast(result.Room, GetLeaveEventType(result));
            }

            return result;
        }

        private void UpdateGameAfterDisconnect(LogicRooms.RoomResult result, LogicRooms.RoomMember member)
        {
            if (result.Room.IsStarted)
            {
                _gameCoordinator.PlayerDisconnected(member);
            }
            else if (result.Room.IsEmpty)
            {
                _gameCoordinator.EndGame(result.Room.Code);
            }
        }

        private void UpdateGameAfterLeave(LogicRooms.RoomResult result, LogicRooms.RoomMember member)
        {
            if (result.Room.IsEmpty)
            {
                _gameCoordinator.EndGame(result.Room.Code);
            }
            else if (result.Room.IsStarted)
            {
                _gameCoordinator.PlayerLeft(member);
            }
        }

        private void ResumeGameIfReturned(LogicRooms.RoomResult result)
        {
            if (result.HasReturned)
            {
                _gameCoordinator.PlayerReturned(new LogicRooms.RoomMember(result.Room.Code, result.PlayerId));
            }
        }
    }
}
