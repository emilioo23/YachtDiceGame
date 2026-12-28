namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Steps of a room before its game: its options, the players who are ready, the computer players and the start.
    /// </summary>
    public interface IRoomPreparation
    {
        /// <summary>
        /// Changes the options of the room. Only the host can do it, and only before the game starts.
        /// </summary>
        /// <param name="member">Room and identifier of the player who asks for the change.</param>
        /// <param name="settings">New options of the room.</param>
        /// <returns>Outcome of the change and the state of the room.</returns>
        RoomResult UpdateSettings(RoomMember member, RoomSettings settings);

        /// <summary>
        /// Saves whether a player is ready to start. It can only change before the game starts.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="isReady">True if the player is ready.</param>
        /// <returns>The new state of the room, or why the change was rejected.</returns>
        RoomResult SetReady(RoomMember member, bool isReady);

        /// <summary>
        /// Adds a computer player to the room. Only the host can do it, before the game starts and while the
        /// room has free places. The computer player is always ready.
        /// </summary>
        /// <param name="member">Room and identifier of the host.</param>
        /// <param name="difficulty">How well the computer player plays.</param>
        /// <returns>Outcome of the change and the state of the room after it.</returns>
        RoomResult AddComputer(RoomMember member, ComputerDifficulty difficulty);

        /// <summary>
        /// Marks the game of the room as started. Only the host can do it and the room needs enough players.
        /// </summary>
        /// <param name="member">Room and identifier of the player who starts the game.</param>
        /// <returns>Outcome of the start and the state of the room.</returns>
        RoomResult StartGame(RoomMember member);
    }
}
