namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Ways in which a player enters a room.
    /// </summary>
    public interface IRoomEntry
    {
        /// <summary>
        /// Creates a room with a new code and puts the player inside as its host.
        /// </summary>
        /// <param name="hostName">Name that the player who creates the room wants to show.</param>
        /// <returns>The state of the new room and the identifier of the host.</returns>
        /// <exception cref="System.ArgumentException">The name is empty.</exception>
        RoomResult CreateRoom(string hostName);

        /// <summary>
        /// Puts the player inside the room that has the code. If another player of the room already uses the
        /// name, a number is added to it. If the game already started, only a player who left it can enter,
        /// and gets the identifier and the avatar from before.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="playerName">Name that the player who enters wants to show.</param>
        /// <returns>Whether the player entered, the state of the room and the identifier of the player.</returns>
        /// <exception cref="System.ArgumentException">The name is empty.</exception>
        RoomResult Join(string roomCode, string playerName);

        /// <summary>
        /// Puts the player inside a room of the list of rooms. A private room also needs its code.
        /// </summary>
        /// <param name="playerName">Name that the player who enters wants to show.</param>
        /// <param name="roomAccess">Room of the list that the player wants to enter and its code.</param>
        /// <returns>Whether the player entered, the state of the room and the identifier of the player.</returns>
        /// <exception cref="System.ArgumentException">The name is empty.</exception>
        RoomResult JoinListed(string playerName, RoomAccess roomAccess);
    }
}
