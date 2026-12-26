using System;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Decides what the host can do to the other players of the room and applies it. It only runs while the room
    /// manager holds the lock.
    /// </summary>
    internal static class RoomHostRules
    {
        /// <summary>
        /// Takes a player out of the room so the player cannot come back.
        /// </summary>
        /// <param name="room">Room where the change happens.</param>
        /// <param name="playerId">Identifier of the player who asks for the change.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult ExpelPlayer(GameRoom room, string playerId, string targetPlayerId)
        {
            RoomStatus status = GetHostActionStatus(room, playerId, targetPlayerId);

            if (status == RoomStatus.Success && IsComputerInStartedGame(room, targetPlayerId))
            {
                status = RoomStatus.GameAlreadyStarted;
            }
            else if (status == RoomStatus.Success)
            {
                room.Expel(targetPlayerId);
            }

            return RoomResult.Create(status, room);
        }

        /// <summary>
        /// Makes another player the host.
        /// </summary>
        /// <param name="room">Room where the change happens.</param>
        /// <param name="playerId">Identifier of the player who asks for the change.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult ChangeHost(GameRoom room, string playerId, string newHostId)
        {
            RoomStatus status = GetHostActionStatus(room, playerId, newHostId);

            if (status == RoomStatus.Success && IsComputer(room, newHostId))
            {
                status = RoomStatus.InvalidTarget;
            }
            else if (status == RoomStatus.Success)
            {
                room.SetHost(newHostId);
            }

            return RoomResult.Create(status, room);
        }

        private static RoomStatus GetHostActionStatus(GameRoom room, string playerId, string targetPlayerId)
        {
            RoomStatus status = RoomStatus.Success;

            if (!room.IsHost(playerId))
            {
                status = RoomStatus.NotHost;
            }
            else if (string.Equals(playerId, targetPlayerId, StringComparison.Ordinal))
            {
                status = RoomStatus.InvalidTarget;
            }
            else if (!room.HasPlayer(targetPlayerId))
            {
                status = RoomStatus.PlayerNotFound;
            }

            return status;
        }

        private static bool IsComputerInStartedGame(GameRoom room, string playerId)
        {
            return room.IsStarted && IsComputer(room, playerId);
        }

        private static bool IsComputer(GameRoom room, string playerId)
        {
            return room.TryGetPlayer(playerId, out RoomPlayer player) && player.IsComputer;
        }
    }
}
