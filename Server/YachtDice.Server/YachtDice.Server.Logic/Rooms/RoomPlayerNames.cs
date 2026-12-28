namespace YachtDice.Server.Logic.Rooms
{
    /// <summary>
    /// Reads the names of the players of a room.
    /// </summary>
    public static class RoomPlayerNames
    {
        /// <summary>
        /// Reads the name of a player.
        /// </summary>
        /// <param name="rooms">Rooms of the server.</param>
        /// <param name="member">Room and identifier of the player.</param>
        /// <returns>The name, or an empty text if the player is not inside.</returns>
        public static string Read(IRoomQueries rooms, RoomMember member)
        {
            string displayName = string.Empty;

            if (rooms.TryGetPlayer(member, out RoomPlayer player))
            {
                displayName = player.DisplayName;
            }

            return displayName;
        }
    }
}
