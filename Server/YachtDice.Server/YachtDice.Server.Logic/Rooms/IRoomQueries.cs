namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Questions about the rooms that do not change anything in them.
    /// </summary>
    public interface IRoomQueries
    {
        /// <summary>
        /// Looks for a player inside a room.
        /// </summary>
        /// <param name="member">Room and identifier of the player.</param>
        /// <param name="player">The player, or null if the room does not exist or the player is not inside.</param>
        /// <returns>True if the room exists and the player is inside.</returns>
        bool TryGetPlayer(RoomMember member, out RoomPlayer player);

        /// <summary>
        /// Finds the host of a room.
        /// </summary>
        /// <param name="roomCode">Code of the room.</param>
        /// <param name="host">The host, when the room exists.</param>
        /// <returns>True if the room exists.</returns>
        bool TryGetHost(string roomCode, out RoomPlayer host);

        /// <summary>
        /// Tells whether two players take part in the same game that is in progress, even if one of them lost the
        /// connection and can still return.
        /// </summary>
        /// <param name="firstName">Name of one of the players.</param>
        /// <param name="secondName">Name of the other player.</param>
        /// <returns><c>true</c> if a room whose game started has both players; a blank name gives
        /// <c>false</c>.</returns>
        bool ArePlayingTogether(string firstName, string secondName);
    }
}
