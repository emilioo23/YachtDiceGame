using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Server.Logic.Moderation;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Decides who can set up a room and start its game, and applies the change. It only runs while the room
    /// manager holds the lock.
    /// </summary>
    internal static class RoomPreparationRules
    {
        /// <summary>
        /// Largest number of players that fit in a room.
        /// </summary>
        public const int MaxCapacity = 4;

        private const int MinCapacity = 2;
        private const int MinPlayersToStart = 2;
        private const int ReadyWaitMinutes = 2;
        private const int MaxRoomNameLength = 30;

        /// <summary>
        /// Changes the options of the room.
        /// </summary>
        /// <param name="room">Room where the change happens.</param>
        /// <param name="playerId">Identifier of the player who asks for the change.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult ChangeSettings(GameRoom room, string playerId, RoomSettings settings)
        {
            RoomStatus status = GetSettingsStatus(room, playerId, settings);

            if (status == RoomStatus.Success)
            {
                room.Settings = new RoomSettings
                {
                    MaxPlayers = settings.MaxPlayers,
                    IsPrivate = settings.IsPrivate,
                    Speed = settings.Speed,
                    Name = TextSpacing.Collapse(settings.Name ?? string.Empty)
                };
            }

            return RoomResult.Create(status, room);
        }

        /// <summary>
        /// Saves whether a player is ready to start.
        /// </summary>
        /// <param name="room">Room where the change happens.</param>
        /// <param name="playerId">Identifier of the player who asks for the change.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult ChangeReady(GameRoom room, string playerId, bool isReady)
        {
            RoomStatus status = RoomStatus.Success;

            if (room.IsStarted)
            {
                status = RoomStatus.GameAlreadyStarted;
            }
            else if (!room.HasPlayer(playerId))
            {
                status = RoomStatus.PlayerNotFound;
            }
            else
            {
                room.SetReady(playerId, isReady);
            }

            return RoomResult.Create(status, room);
        }

        /// <summary>
        /// Starts the game without the players who did not confirm in time.
        /// </summary>
        /// <param name="room">Room where the change happens.</param>
        /// <param name="playerId">Identifier of the player who asks for the change.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult StartRoomGame(GameRoom room, string playerId)
        {
            DateTime waitedEnough = DateTime.UtcNow.AddMinutes(-ReadyWaitMinutes);
            Func<RoomPlayer, bool> isNotReady = player => !player.IsReady && !room.IsHost(player.Id);
            Func<RoomPlayer, bool> canStillConfirm = player => player.JoinedAt > waitedEnough;
            List<RoomPlayer> notReady = room.Players.Where(isNotReady).ToList();
            Func<RoomPlayer, bool> hasWaitedTooLong = player => !canStillConfirm(player);
            int waitedTooLong = notReady.Count(hasWaitedTooLong);
            RoomStatus status = GetStartStatus(room, playerId, waitedTooLong);
            RoomResult result = RoomResult.CreateFailed(status);
            bool isWaitingForSomeone = notReady.Any(canStillConfirm);

            if (status == RoomStatus.Success && isWaitingForSomeone)
            {
                result = RoomResult.CreateFailed(RoomStatus.PlayersNotReady);
            }
            else if (status == RoomStatus.Success)
            {
                result = StartWithoutPlayers(room, notReady);
            }

            return result;
        }

        private static RoomStatus GetSettingsStatus(GameRoom room, string playerId, RoomSettings settings)
        {
            RoomStatus status = RoomStatus.Success;

            if (!room.IsHost(playerId))
            {
                status = RoomStatus.NotHost;
            }
            else if (room.IsStarted)
            {
                status = RoomStatus.GameAlreadyStarted;
            }
            else if (!AreValidSettings(room, settings))
            {
                status = RoomStatus.InvalidSettings;
            }

            return status;
        }

        private static bool AreValidSettings(GameRoom room, RoomSettings settings)
        {
            bool isWithinCapacity = settings != null
                && settings.MaxPlayers >= MinCapacity
                && settings.MaxPlayers <= MaxCapacity;
            bool hasPlaceForPlayers = isWithinCapacity && settings.MaxPlayers >= room.Players.Count;
            bool hasValidName = settings?.Name == null
                || TextSpacing.Collapse(settings.Name).Length <= MaxRoomNameLength;
            bool hasKnownSpeed = hasPlaceForPlayers && Enum.IsDefined(typeof(GameSpeed), settings.Speed);

            return hasValidName && hasKnownSpeed;
        }

        private static RoomResult StartWithoutPlayers(GameRoom room, List<RoomPlayer> leftOutPlayers)
        {
            List<string> leftOutIds = leftOutPlayers.Select(player => player.Id).ToList();

            foreach (string leftOutId in leftOutIds)
            {
                room.RemovePlayer(leftOutId);
            }

            room.IsStarted = true;

            return RoomResult.CreateStarted(room.ToDetails(), leftOutIds);
        }

        private static RoomStatus GetStartStatus(GameRoom room, string playerId, int leftOutCount)
        {
            RoomStatus status = RoomStatus.Success;

            if (!room.IsHost(playerId))
            {
                status = RoomStatus.NotHost;
            }
            else if (room.IsStarted)
            {
                status = RoomStatus.GameAlreadyStarted;
            }
            else if (room.Players.Count - leftOutCount < MinPlayersToStart)
            {
                status = RoomStatus.NotEnoughPlayers;
            }

            return status;
        }
    }
}
