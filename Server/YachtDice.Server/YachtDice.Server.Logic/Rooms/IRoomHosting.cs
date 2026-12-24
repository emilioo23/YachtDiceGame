namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// What the host can do with the other players of the room.
    /// </summary>
    public interface IRoomHosting
    {
        /// <summary>
        /// Takes another player out of the room for good, also during the game. Only the host can do it. The
        /// expelled player cannot come back to a game in progress. A computer player is also removed with this
        /// method, but only before the game starts, because the game cannot continue without one of its players.
        /// </summary>
        /// <param name="member">Room and identifier of the host who expels the player.</param>
        /// <param name="targetPlayerId">Identifier of the player to expel.</param>
        /// <returns>Outcome of the expulsion and the state of the room after it.</returns>
        RoomResult KickPlayer(RoomMember member, string targetPlayerId);

        /// <summary>
        /// Makes another player of the room the host. Only the current host can do it.
        /// </summary>
        /// <param name="member">Room and identifier of the current host.</param>
        /// <param name="newHostId">Identifier of the player who becomes the host.</param>
        /// <returns>Outcome of the change and the state of the room after it.</returns>
        RoomResult TransferHost(RoomMember member, string newHostId);

        /// <summary>
        /// Adds a computer player to the room. Only the host can do it, before the game starts and while the
        /// room has free places. The computer player is always ready.
        /// </summary>
        /// <param name="member">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change and the state of the room after it.</returns>
        RoomResult AddComputer(RoomMember member, ComputerDifficulty difficulty);
    }
}
