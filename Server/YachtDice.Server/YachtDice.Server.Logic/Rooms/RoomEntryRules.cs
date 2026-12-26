using YachtDice.Server.Logic.Avatars;

namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Decides who can enter a room and puts the player inside. It only runs while the room manager holds the lock.
    /// </summary>
    internal static class RoomEntryRules
    {
        private const int ComputerLevel = 0;
        private const string ComputerName = "CPU";

        /// <summary>
        /// Puts a person inside the room or returns the person to the game that is in progress.
        /// </summary>
        /// <param name="room">Room to enter.</param>
        /// <param name="applicant">Person who wants to enter.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult AddPlayer(GameRoom room, RoomApplicant applicant)
        {
            RoomResult result;

            if (room.IsExpelled(applicant.Name))
            {
                result = RoomResult.CreateFailed(RoomStatus.PlayerExpelled);
            }
            else if (room.TryReturnPlayer(applicant.Name, out RoomPlayer returned))
            {
                result = RoomResult.CreateReturned(room.ToDetails(), returned.Id);
            }
            else if (room.IsStarted && room.TryFindPerson(applicant.Name, out RoomPlayer present))
            {
                result = RoomResult.CreateReturned(room.ToDetails(), present.Id);
            }
            else
            {
                result = EnterNewPlayer(room, applicant);
            }

            return result;
        }

        /// <summary>
        /// Puts a person inside the room if the room is public or the code is right.
        /// </summary>
        /// <param name="room">Room to enter.</param>
        /// <param name="applicant">Person who wants to enter.</param>
        /// <param name="accessCode">Code that the person typed.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult JoinWithAccessCode(GameRoom room, RoomApplicant applicant, string accessCode)
        {
            RoomResult result;

            if (room.Settings.IsPrivate && !room.HasCode(accessCode))
            {
                result = RoomResult.CreateFailed(RoomStatus.InvalidAccessCode);
            }
            else
            {
                result = AddPlayer(room, applicant);
            }

            return result;
        }

        /// <summary>
        /// Puts a computer player inside the room. Only the host can do it.
        /// </summary>
        /// <param name="room">Room where the change happens.</param>
        /// <param name="playerId">Identifier of the player who asks for the change.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome and state of the room.</returns>
        public static RoomResult EnterComputer(GameRoom room, string playerId, ComputerDifficulty difficulty)
        {
            RoomStatus status = RoomStatus.NotHost;

            if (room.IsHost(playerId))
            {
                status = GetJoinStatus(room);
            }

            if (status == RoomStatus.Success)
            {
                RoomPlayer computer =
                    room.AddPlayer(new RoomApplicant(ComputerName, AvatarService.DefaultAvatarId, ComputerLevel));

                computer.IsComputer = true;
                computer.IsReady = true;
                computer.Difficulty = difficulty;
            }

            return RoomResult.Create(status, room);
        }

        private static RoomResult EnterNewPlayer(GameRoom room, RoomApplicant applicant)
        {
            RoomStatus status = GetJoinStatus(room);
            RoomResult result;

            if (status == RoomStatus.Success)
            {
                RoomPlayer player = room.AddPlayer(applicant);

                result = RoomResult.CreateEntered(room.ToDetails(), player.Id);
            }
            else
            {
                result = RoomResult.CreateFailed(status);
            }

            return result;
        }

        private static RoomStatus GetJoinStatus(GameRoom room)
        {
            RoomStatus status = RoomStatus.Success;

            if (room.IsStarted)
            {
                status = RoomStatus.GameAlreadyStarted;
            }
            else if (room.Players.Count >= room.Settings.MaxPlayers)
            {
                status = RoomStatus.RoomFull;
            }

            return status;
        }
    }
}
